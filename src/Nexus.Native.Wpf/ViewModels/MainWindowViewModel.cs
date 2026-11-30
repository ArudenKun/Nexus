using AsyncAwaitBestPractices;
using DisposableGenerator;
using Microsoft.Extensions.Logging;
using Nexus.Events;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Local;

namespace Nexus.ViewModels;

[GenerateDisposable]
public partial class MainWindowViewModel : ViewModel
{
    private bool _suppressBroadcast;

    [DisposeMember]
    private CancellationTokenSource? _remoteBusyCts;

    public MainWindowViewModel(ILocalEventBus localEventBus)
    {
        RegisterDisposable(
            localEventBus.Subscribe(new ActionEventHandler<GlobalBusyEvent>(OnGlobalBusyAsync))
        );
    }

    private Task OnGlobalBusyAsync(GlobalBusyEvent eventData)
    {
        // Don't fight our own broadcasts (rare race when a single VM is the driver).
        if (_suppressBroadcast)
            return Task.CompletedTask;

        _remoteBusyCts?.Cancel();
        _remoteBusyCts?.Dispose();
        _remoteBusyCts = null;

        _suppressBroadcast = true;
        try
        {
            IsBusy = eventData.IsBusy;
            BusyText = eventData.IsBusy ? eventData.Message ?? string.Empty : string.Empty;
        }
        finally
        {
            _suppressBroadcast = false;
        }

        if (eventData is { IsBusy: true, Duration: { } duration })
        {
            _remoteBusyCts = new CancellationTokenSource();
            AutoHideRemoteBusyAsync(duration, _remoteBusyCts.Token)
                .SafeFireAndForget(ex => Logger.LogError(ex, "An error occured"));
        }

        return Task.CompletedTask;
    }

    private async Task AutoHideRemoteBusyAsync(TimeSpan duration, CancellationToken token)
    {
        try
        {
            await Task.Delay(duration, token);
            _suppressBroadcast = true;
            try
            {
                IsBusy = false;
                BusyText = string.Empty;
            }
            finally
            {
                _suppressBroadcast = false;
            }
        }
        catch (TaskCanceledException)
        {
            // Superseded by a newer message; nothing to do
        }
    }

    partial void OnDisposing()
    {
        _remoteBusyCts?.Cancel();
    }
}
