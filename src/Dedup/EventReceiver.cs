using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Webhooks.Dedup;

/// <summary>
/// Calls the handler once per event, dropping repeat deliveries.
/// See NOTES.md for the reasoning behind the key and the time windows.
/// </summary>
public sealed class EventReceiver : IEventReceiver
{
    // Repeats can arrive up to 24h after the first delivery; the extra hour absorbs clock skew.
    private static readonly TimeSpan IdWindow = TimeSpan.FromHours(25);

    // Events without an ID are matched on content, so only catch quick network repeats.
    private static readonly TimeSpan NoIdWindow = TimeSpan.FromMinutes(2);

    private const char Separator = '\u001F';

    private readonly IEventHandler _handler;
    // A 16-byte hash of each key instead of the string: about 4x less memory at full traffic.
    private readonly HashSet<UInt128> _seen = new();
    private readonly Dictionary<string, SourceState> _sources = new(StringComparer.Ordinal);

    public EventReceiver(IEventHandler handler)
    {
        _handler = handler;
    }

    public bool Receive(WebhookEvent evt)
    {
        var source = GetSource(evt.Source);

        // Each server's clock is only compared with itself: clocks are not synchronized.
        if (evt.Timestamp > source.Clock)
        {
            source.Clock = evt.Timestamp;
        }

        while (source.Expiries.TryPeek(out var expiredKey, out var expiry) && expiry <= source.Clock)
        {
            source.Expiries.Dequeue();
            _seen.Remove(expiredKey);
        }

        // Event IDs are unique only per server, so the source is part of the key.
        // Without an ID, the key is the content; the empty field keeps it apart from ID keys.
        var hasId = !string.IsNullOrEmpty(evt.EventId);
        var key = Hash(hasId
            ? string.Join(Separator, evt.Source, evt.EventId)
            : string.Join(Separator, evt.Source, string.Empty, evt.Type, evt.Repo, evt.PullRequest));

        if (_seen.Contains(key))
        {
            return true;
        }

        // Record the event only once it was handled. If the handler throws, the server
        // gets a 500 and sends the event again.
        _handler.Handle(evt);

        _seen.Add(key);
        source.Expiries.Enqueue(key, evt.Timestamp + (hasId ? IdWindow : NoIdWindow));
        return true;
    }

    // MD5 is used only as a fast, built-in 128-bit fingerprint, not for security.
    private static UInt128 Hash(string key)
    {
        Span<byte> digest = stackalloc byte[MD5.HashSizeInBytes];
        MD5.HashData(Encoding.UTF8.GetBytes(key), digest);
        return MemoryMarshal.Read<UInt128>(digest);
    }

    private SourceState GetSource(string name)
    {
        if (!_sources.TryGetValue(name, out var state))
        {
            state = new SourceState();
            _sources.Add(name, state);
        }

        return state;
    }

    private sealed class SourceState
    {
        public DateTimeOffset Clock { get; set; } = DateTimeOffset.MinValue;

        public PriorityQueue<UInt128, DateTimeOffset> Expiries { get; } = new();
    }
}
