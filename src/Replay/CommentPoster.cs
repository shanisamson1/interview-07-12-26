using System.Globalization;

namespace Webhooks.Replay;

/// <summary>
/// Stands in for the real handler, which comments on the pull request through the
/// server's API. Like the real one, it fails now and then.
/// </summary>
internal sealed class CommentPoster : IEventHandler, IDisposable
{
    private readonly HashSet<string> _failedOnce = new();
    private readonly StreamWriter _handled;

    public CommentPoster(string handledPath)
    {
        _handled = new StreamWriter(handledPath);
        _handled.WriteLine("timestamp\tsource\tevent_id\ttype\trepo\tpr");
    }

    public long Calls { get; private set; }

    public long Succeeded { get; private set; }

    public long Failed { get; private set; }

    public void Handle(WebhookEvent evt)
    {
        Calls++;
        var key = $"{evt.Source}|{evt.EventId}|{evt.Type}|{evt.Repo}|{evt.PullRequest}";
        if (StableHash(key) % 200 == 0 && _failedOnce.Add(key))
        {
            Failed++;
            throw new IOException("The pull request API answered 503.");
        }

        Succeeded++;
        _handled.Write(evt.Timestamp.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));
        _handled.Write('\t');
        _handled.Write(evt.Source);
        _handled.Write('\t');
        _handled.Write(evt.EventId);
        _handled.Write('\t');
        _handled.Write(evt.Type);
        _handled.Write('\t');
        _handled.Write(evt.Repo);
        _handled.Write('\t');
        _handled.WriteLine(evt.PullRequest.ToString(CultureInfo.InvariantCulture));
    }

    public void Dispose() => _handled.Dispose();

    private static ulong StableHash(string text)
    {
        var hash = 14695981039346656037UL;
        foreach (var c in text)
        {
            hash = (hash ^ c) * 1099511628211UL;
        }

        hash ^= hash >> 33;
        hash *= 0xFF51AFD7ED558CCDUL;
        hash ^= hash >> 33;
        return hash;
    }
}
