using System.Globalization;

namespace Webhooks.Replay;

/// <summary>
/// Plays a recorded stream the way the sending servers would: deliveries in file order,
/// plus a redelivery whenever a delivery was answered with 500 (see docs/provider.md).
/// </summary>
internal sealed class ProviderReplay
{
    private static readonly TimeSpan[] RetryDelays =
    {
        TimeSpan.FromSeconds(10),
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(6),
    };

    private readonly string _path;
    private readonly PriorityQueue<(WebhookEvent Event, int Attempt), DateTimeOffset> _retries = new();

    public ProviderReplay(string path)
    {
        _path = path;
    }

    public long FromFile { get; private set; }

    public long Redelivered { get; private set; }

    public long GivenUp { get; private set; }

    public IEnumerable<(WebhookEvent Event, int Attempt)> Deliveries()
    {
        foreach (var evt in ReadFile())
        {
            while (_retries.TryPeek(out var retry, out var due) && due <= evt.Timestamp)
            {
                _retries.Dequeue();
                Redelivered++;
                yield return retry;
            }

            FromFile++;
            yield return (evt, 0);
        }

        while (_retries.TryDequeue(out var retry, out _))
        {
            Redelivered++;
            yield return retry;
        }
    }

    public void Rejected(WebhookEvent evt, int attempt)
    {
        if (attempt >= RetryDelays.Length)
        {
            GivenUp++;
            return;
        }

        var due = evt.Timestamp + RetryDelays[attempt];
        _retries.Enqueue((evt with { Timestamp = due }, attempt + 1), due);
    }

    private IEnumerable<WebhookEvent> ReadFile()
    {
        foreach (var line in File.ReadLines(_path))
        {
            if (line.Length == 0 || line.StartsWith("timestamp", StringComparison.Ordinal))
            {
                continue;
            }

            var fields = line.Split('\t');
            yield return new WebhookEvent(
                DateTimeOffset.Parse(fields[0], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
                fields[1],
                fields[2],
                fields[3],
                fields[4],
                int.Parse(fields[5], CultureInfo.InvariantCulture));
        }
    }
}
