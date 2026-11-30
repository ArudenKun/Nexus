namespace Nexus.Events;

public class GlobalBusyEvent
{
    public bool IsBusy { get; }
    public TimeSpan? Duration { get; }
    public string? Message { get; }

    public GlobalBusyEvent(bool isBusy)
        : this(isBusy, duration: null, message: null) { }

    public GlobalBusyEvent(bool isBusy, string? message)
        : this(isBusy, duration: null, message: message) { }

    public GlobalBusyEvent(bool isBusy, TimeSpan? duration, string? message = null)
    {
        IsBusy = isBusy;
        Duration = duration;
        Message = message;
    }
}
