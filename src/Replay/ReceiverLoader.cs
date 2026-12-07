using System.Reflection;

namespace Webhooks.Replay;

/// <summary>Lets a harness-side dependency add lines to the report.</summary>
internal interface IReportsUsage
{
    IEnumerable<(string Label, string Value)> Report(long deliveries);
}

/// <summary>
/// Finds the receiver to run: the class named EventReceiver, or the only class that
/// implements IEventReceiver. Its constructor gets the handler, plus any other
/// dependency this harness knows how to supply.
/// </summary>
internal static class ReceiverLoader
{
    public static IEventReceiver Create(IEventHandler handler, List<object> services)
    {
        var type = FindReceiverType();
        foreach (var constructor in type.GetConstructors().OrderByDescending(c => c.GetParameters().Length))
        {
            var created = new List<object>();
            var arguments = constructor.GetParameters().Select(p => Resolve(p, handler, created)).ToArray();
            if (arguments.Any(a => a is Unresolved))
            {
                continue;
            }

            services.AddRange(created);
            return (IEventReceiver)constructor.Invoke(arguments);
        }

        throw new InvalidOperationException(
            $"{type.FullName} has no public constructor this harness can call. Expected one that takes an IEventHandler.");
    }

    private static object? Resolve(ParameterInfo parameter, IEventHandler handler, List<object> created)
    {
        if (parameter.ParameterType.IsInstanceOfType(handler))
        {
            return handler;
        }

        var implementation = typeof(ReceiverLoader).Assembly.GetTypes().FirstOrDefault(t =>
            t is { IsClass: true, IsAbstract: false }
            && parameter.ParameterType.IsAssignableFrom(t)
            && t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, Type.EmptyTypes) is not null);
        if (implementation is not null)
        {
            var instance = Activator.CreateInstance(implementation, nonPublic: true)!;
            created.Add(instance);
            return instance;
        }

        return parameter.HasDefaultValue ? parameter.DefaultValue : Unresolved.Instance;
    }

    private static Type FindReceiverType()
    {
        var candidates = new List<Type>();
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "*.dll"))
        {
            Assembly assembly;
            try
            {
                assembly = Assembly.LoadFrom(file);
            }
            catch (BadImageFormatException)
            {
                continue;
            }

            if (assembly == typeof(ReceiverLoader).Assembly)
            {
                continue;
            }

            candidates.AddRange(assembly.GetTypes().Where(t =>
                t is { IsClass: true, IsAbstract: false } && typeof(IEventReceiver).IsAssignableFrom(t)));
        }

        var named = candidates.FirstOrDefault(t => t.Name == "EventReceiver");
        if (named is not null)
        {
            return named;
        }

        return candidates.Count == 1
            ? candidates[0]
            : throw new InvalidOperationException(
                $"Expected a class named EventReceiver, or exactly one IEventReceiver implementation; found {candidates.Count}.");
    }

    private sealed class Unresolved
    {
        public static readonly Unresolved Instance = new();
    }
}
