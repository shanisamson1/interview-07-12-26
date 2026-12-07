namespace Webhooks.Dedup;

public sealed class EventReceiver : IEventReceiver
{
    private readonly IEventHandler _handler;
    private readonly HashSet<string> _seen = new();

    public EventReceiver(IEventHandler handler)
    {
        _handler = handler;
    }

    public bool Receive(WebhookEvent evt)
    {
        if (!_seen.Add(evt.EventId))
        {
            return true;
        }

        _handler.Handle(evt);
        return true;
    }
}
