namespace Webhooks;

/// <summary>One delivery of an event, as received from a source-control server.</summary>
/// <param name="Timestamp">Delivery time according to the sending server (see docs/provider.md).</param>
/// <param name="Source">Name of the server that sent the delivery.</param>
/// <param name="EventId">The sending server's ID for the event.</param>
/// <param name="Type">pr_opened, pr_updated, pr_merged or pr_closed.</param>
/// <param name="Repo">Repository name.</param>
/// <param name="PullRequest">Pull request number within the repository.</param>
public sealed record WebhookEvent(
    DateTimeOffset Timestamp,
    string Source,
    string EventId,
    string Type,
    string Repo,
    int PullRequest);
