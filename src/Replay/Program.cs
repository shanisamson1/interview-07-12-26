using System.Diagnostics;
using Webhooks;
using Webhooks.Replay;

var path = args.Length > 0 ? args[0] : Path.Combine("data", "sample.tsv");
if (!File.Exists(path))
{
    Console.Error.WriteLine($"No such file: {path}");
    return 1;
}

Directory.CreateDirectory("out");
var handledPath = Path.Combine("out", "handled.tsv");

var services = new List<object>();
using var poster = new CommentPoster(handledPath);
var receiver = ReceiverLoader.Create(poster, services);
var provider = new ProviderReplay(path);

long deliveries = 0, answered200 = 0, answered500 = 0, peakHeap = 0;
var clock = Stopwatch.StartNew();

foreach (var (evt, attempt) in provider.Deliveries())
{
    bool ok;
    try
    {
        ok = receiver.Receive(evt);
    }
    catch (Exception e) when (e is not OutOfMemoryException)
    {
        ok = false;
    }

    deliveries++;
    if (ok)
    {
        answered200++;
    }
    else
    {
        answered500++;
        provider.Rejected(evt, attempt);
    }

    if ((deliveries & 0x3FFF) == 0)
    {
        peakHeap = Math.Max(peakHeap, GC.GetTotalMemory(false));
    }
}

clock.Stop();
peakHeap = Math.Max(peakHeap, GC.GetTotalMemory(false));

Console.WriteLine();
Console.WriteLine($"Replayed {path} through {receiver.GetType().FullName}");
Console.WriteLine();
Line("deliveries", $"{deliveries:N0}  ({provider.FromFile:N0} from the file, {provider.Redelivered:N0} redelivered after a 500)");
Line("answered 200", $"{answered200:N0}");
Line("answered 500", $"{answered500:N0}");
Line("handler calls", $"{poster.Calls:N0}  ({poster.Succeeded:N0} succeeded, {poster.Failed:N0} failed)");
foreach (var service in services.OfType<IReportsUsage>())
{
    foreach (var (label, value) in service.Report(deliveries))
    {
        Line(label, value);
    }
}

Line("managed heap, peak", $"{peakHeap / (1024.0 * 1024.0):N0} MB  (limit 512 MB)");
Line("speed", $"{deliveries / Math.Max(clock.Elapsed.TotalSeconds, 1e-9):N0} deliveries/s");
Console.WriteLine();
Console.WriteLine($"Every event the handler completed is listed in {handledPath}.");
return 0;

static void Line(string label, string value) => Console.WriteLine($"  {label,-20} {value}");
