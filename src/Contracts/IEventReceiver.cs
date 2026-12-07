namespace Webhooks;

/// <summary>Entry point for incoming deliveries.</summary>
public interface IEventReceiver
{
    /// <summary>
    /// Called once per delivery. Returning true answers the server with 200.
    /// Returning false, or throwing, answers it with 500.
    /// </summary>
    bool Receive(WebhookEvent evt);
}
