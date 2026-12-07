namespace Webhooks;

/// <summary>
/// Reacts to an event, for example by commenting on the pull request.
/// Throws when the reaction could not be completed.
/// </summary>
public interface IEventHandler
{
    void Handle(WebhookEvent evt);
}
