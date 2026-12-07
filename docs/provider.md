# Webhook delivery notes

Taken from the source-control vendor's administrator guide.

## Delivery and retries

- Each event is sent as an HTTP request. Any 2xx answer means "received".
- On any other answer, or no answer, the server sends the event again, with a growing
  delay between attempts, for up to 24 hours. After that it gives up.
- Delivery is at least once. A server can send an event again even after a 2xx answer,
  for example after a network timeout or a failover on its side. Most of these repeats
  arrive within seconds, but one can arrive at any point in the 24-hour period.
- Events are not guaranteed to arrive in the order they happened.

## Fields

| Field | Notes |
|---|---|
| `timestamp` | Set by the sending server's own clock when it sends the request. Servers' clocks are not synchronized with each other or with yours. |
| `source` | The name of the server that sent the event. A customer usually runs several. |
| `event_id` | Identifies the event, and is the same on every delivery of it. Unique per server. A UUID on current releases; a sequence number on the `legacy-dc` line. Releases older than 4.2 do not send an event ID for some event types. |
| `type` | `pr_opened`, `pr_updated`, `pr_merged` or `pr_closed`. |
| `repo`, `pr` | The repository and the pull request number the event is about. |
