using AsyncNavigation.Abstractions;
using DisposableGenerator;
using Microsoft.Extensions.Hosting;
using Nexus.Events;
using Nexus.Regions;
using Nexus.Views;
using R3;
using R3.ObservableEvents;
using Volo.Abp.EventBus.Local;
using Wpf.Ui.Violeta.Controls;

namespace Nexus.Services.Auth;

[GenerateDisposable]
public partial class AuthStateWatcherHostedService : IHostedService
{
    [DisposeMember]
    private readonly SemaphoreSlim _navigationLock = new(1, 1);

    private volatile object? _currentView;

    public AuthStateWatcherHostedService(
        AuthService authService,
        ILocalEventBus localEventBus,
        IServiceProvider serviceProvider,
        IRegionManager regionManager
    )
    {
        AuthService = authService;
        LocalEventBus = localEventBus;
        ServiceProvider = serviceProvider;
        RegionManager = regionManager;
    }

    protected AuthService AuthService { get; }
    protected ILocalEventBus LocalEventBus { get; }
    protected IServiceProvider ServiceProvider { get; }
    protected IRegionManager RegionManager { get; }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var builder = Disposable.CreateBuilder();

        AuthService
            .Events()
            .TokenExpired.SubscribeAwait(async (_, _) => await NavigateToLoginAsync())
            .AddTo(ref builder);
        AuthService
            .Events()
            .Logout.SubscribeAwait(async (_, _) => await NavigateToLoginAsync())
            .AddTo(ref builder);
        RegionManager
            .GetRegion(RegionNames.Main)
            .Events()
            .Navigated.Subscribe(args => _currentView = args.Context.IndicatorHost.Value?.Host)
            .AddTo(ref builder);

        RegisterDisposable(builder.Build());

        return Task.CompletedTask;
    }

    private async Task NavigateToLoginAsync()
    {
        if (_currentView is LoginView)
            return;

        await _navigationLock.WaitAsync();
        try
        {
            if (_currentView is LoginView)
                return;

            var result = await RegionManager.RequestNavigateAsync<LoginView>(RegionNames.Main);
            await LocalEventBus.PublishAsync(new GlobalBusyEvent(true));
            if (result.IsSuccessful)
                Toast.Warning("You have been logged out");
            await LocalEventBus.PublishAsync(new GlobalBusyEvent(false));
        }
        finally
        {
            _navigationLock.Release();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
