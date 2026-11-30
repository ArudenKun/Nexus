using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using AsyncAwaitBestPractices;
using AutoInterfaceAttributes;
using CommunityToolkit.Mvvm.ComponentModel;
using Configuration.Writable;
using DisposableGenerator;
using Humanizer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexus.Options;
using R3;
using R3.ObservableEvents;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DynamicProxy;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Wpf.Ui.Violeta.Controls;

namespace Nexus.ViewModels;

public enum BusyMode
{
    /// <summary>Cancels any in-flight busy operation and replaces it (e.g., search/filter).</summary>
    CancelPrevious,

    /// <summary>Ignores the call if another busy operation is already running (e.g., double-click protection).</summary>
    IgnoreIfBusy,

    /// <summary>Runs operations in parallel and keeps IsBusy true until all finish.</summary>
    Concurrent,
}

[AutoInterface(
    Inheritance = [
        typeof(IDisposable),
        typeof(INotifyPropertyChanged),
        typeof(INotifyPropertyChanging),
    ]
)]
[GenerateDisposable]
public abstract partial class ViewModel
    : ObservableObject,
        IViewModel,
        IUnitOfWorkEnabled,
        IHasExtraProperties,
        ITransientDependency
{
    protected ViewModel()
    {
        ExtraProperties = new ExtraPropertyDictionary();
        this.SetDefaultsForExtraProperties();

        // RegisterDisposable(this.Events().PropertyChanged.Subscribe(args => ValidateProperty(args)));
    }

    #region  Properties


    public required ITransientCachedServiceProvider LazyServiceProvider { protected get; init; }

    protected Type UnProxiedType => ProxyHelper.GetUnProxiedType(GetType());

    protected IServiceProvider ServiceProvider =>
        LazyServiceProvider.GetRequiredService<IServiceProvider>();

    protected ILoggerFactory LoggerFactory =>
        LazyServiceProvider.GetRequiredService<ILoggerFactory>();

    protected ILogger Logger =>
        LazyServiceProvider.GetService<ILogger>(_ =>
            LoggerFactory.CreateLogger(UnProxiedType.FullName!)
        );

    protected IUnitOfWorkManager UnitOfWorkManager =>
        LazyServiceProvider.GetRequiredService<IUnitOfWorkManager>();

    protected IClock Clock => LazyServiceProvider.GetRequiredService<IClock>();

    protected IGuidGenerator GuidGenerator =>
        LazyServiceProvider.GetRequiredService<IGuidGenerator>();

    protected ILocalEventBus LocalEventBus =>
        LazyServiceProvider.GetRequiredService<ILocalEventBus>();

    protected IWritableOptions<ApplicationOptions> ApplicationOptions =>
        LazyServiceProvider.GetRequiredService<IWritableOptions<ApplicationOptions>>();

    protected ApplicationOptions CurrentApplicationOptions => ApplicationOptions.CurrentValue;

    public ExtraPropertyDictionary ExtraProperties { get; }

    #endregion

    #region Busy

    private sealed class BusyGeneration
    {
        public CancellationTokenSource Cts { get; } = new();
        public int RefCount;
        public bool IsAbandoned;
    }

    private readonly Lock _busyLock = new();
    private BusyGeneration? _currentGeneration;
    private int _activeOperations;

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string BusyText { get; set; } = string.Empty;

    protected virtual void SetBusy(
        Func<Task> func,
        string busyText = "",
        BusyMode mode = BusyMode.CancelPrevious,
        bool showException = true,
        CancellationToken cancellationToken = default,
        [CallerMemberName] string? caller = null
    ) => SetBusy(_ => func(), busyText, mode, showException, cancellationToken, caller);

    protected virtual void SetBusy(
        Func<CancellationToken, Task> func,
        string busyText = "",
        BusyMode mode = BusyMode.CancelPrevious,
        bool showException = true,
        CancellationToken cancellationToken = default,
        [CallerMemberName] string? caller = null
    ) =>
        SetBusyAsync(func, busyText, mode, showException, cancellationToken)
            .SafeFireAndForget(ex =>
                Logger.LogError(
                    ex,
                    "An unhandled error occurred in {Type}:{Caller}",
                    UnProxiedType.FullName,
                    caller
                )
            );

    protected virtual Task SetBusyAsync(
        Func<Task> func,
        string busyText = "",
        BusyMode mode = BusyMode.CancelPrevious,
        bool showException = true,
        CancellationToken cancellationToken = default
    ) => SetBusyAsync(_ => func(), busyText, mode, showException, cancellationToken);

    protected virtual async Task SetBusyAsync(
        Func<CancellationToken, Task> func,
        string busyText = "",
        BusyMode mode = BusyMode.CancelPrevious,
        bool showException = true,
        CancellationToken cancellationToken = default
    )
    {
        await TrySetBusyAsync<object?>(
            async ct =>
            {
                await func(ct);
                return null;
            },
            busyText,
            mode,
            showException,
            cancellationToken
        );
    }

    protected virtual Task<(bool Success, TResult? Value)> TrySetBusyAsync<TResult>(
        Func<Task<TResult>> func,
        string busyText = "",
        BusyMode mode = BusyMode.CancelPrevious,
        bool showException = true,
        CancellationToken cancellationToken = default
    ) => TrySetBusyAsync(_ => func(), busyText, mode, showException, cancellationToken);

    protected virtual async Task<(bool Success, TResult? Value)> TrySetBusyAsync<TResult>(
        Func<CancellationToken, Task<TResult>> func,
        string busyText = "",
        BusyMode mode = BusyMode.CancelPrevious,
        bool showException = true,
        CancellationToken cancellationToken = default
    )
    {
        BusyGeneration generation;
        BusyGeneration? generationToCancel = null;

        lock (_busyLock)
        {
            if (mode == BusyMode.IgnoreIfBusy && _activeOperations > 0)
            {
                return (false, default);
            }

            if (mode == BusyMode.CancelPrevious)
            {
                generationToCancel = _currentGeneration;
                _currentGeneration = null;
            }

            _currentGeneration ??= new BusyGeneration();
            generation = _currentGeneration;
            generation.RefCount++;
            _activeOperations++;
        }

        CancelGeneration(generationToCancel);

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            generation.Cts.Token,
            cancellationToken
        );

        SetBusyState(isBusy: true, busyText);

        try
        {
            linkedCts.Token.ThrowIfCancellationRequested();
            var result = await func(linkedCts.Token);
            return (true, result);
        }
        catch (OperationCanceledException) when (linkedCts.IsCancellationRequested)
        {
            return (false, default);
        }
        catch (Exception ex)
        {
            if (!LogException(ex, shouldCatch: true, shouldDisplay: showException))
            {
                throw;
            }

            return (false, default);
        }
        finally
        {
            bool shouldReset;

            lock (_busyLock)
            {
                if (!generation.IsAbandoned)
                {
                    _activeOperations--;
                    if (_activeOperations == 0 && ReferenceEquals(_currentGeneration, generation))
                    {
                        _currentGeneration = null;
                    }
                }

                shouldReset = !generation.IsAbandoned && _activeOperations == 0;
            }

            ReleaseGeneration(generation);

            if (shouldReset)
            {
                ResetBusyState();
            }
        }
    }

    protected virtual void CancelBusy()
    {
        BusyGeneration? generationToCancel;

        lock (_busyLock)
        {
            generationToCancel = _currentGeneration;
            if (generationToCancel is not null)
            {
                generationToCancel.IsAbandoned = true;
            }

            _currentGeneration = null;
            _activeOperations = 0;
        }

        ResetBusyState();
        CancelGeneration(generationToCancel);
    }

    private void CancelGeneration(BusyGeneration? generation)
    {
        if (generation is null)
            return;

        lock (_busyLock)
        {
            if (generation.RefCount <= 0)
                return;

            generation.RefCount++;
        }

        try
        {
            generation.Cts.Cancel();
        }
        finally
        {
            ReleaseGeneration(generation);
        }
    }

    private void ReleaseGeneration(BusyGeneration generation)
    {
        bool shouldDispose;

        lock (_busyLock)
        {
            generation.RefCount--;
            shouldDispose = generation.RefCount == 0;
        }

        if (shouldDispose)
        {
            generation.Cts.Dispose();
        }
    }

    protected virtual void SetBusyState(bool isBusy, string busyText)
    {
        IsBusy = isBusy;
        BusyText = busyText;
    }

    protected virtual void ResetBusyState() => SetBusyState(isBusy: false, busyText: string.Empty);

    #endregion

    protected virtual bool LogException(
        Exception? ex,
        bool shouldCatch = false,
        bool shouldDisplay = false
    )
    {
        if (ex is null)
            return shouldCatch;

        Logger.LogException(ex);

        if (shouldDisplay)
        {
            var message = ex is IUserFriendlyException or IBusinessException
                ? ex.Message
                : "An unexpected error occurred. Please try again.";

            Toast.Error(message, time: (int)3.Seconds().TotalSeconds);
        }

        return shouldCatch;
    }

    protected virtual void OnAllPropertiesChanged() => OnPropertyChanged(string.Empty);
}
