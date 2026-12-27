using System.Reflection;
using AuroraTweaks.Core.Abstractions;

namespace AuroraTweaks.Core.Engine;

/// <summary>Reflection-based discovery of every non-abstract BaseOptimization with a parameterless constructor.</summary>
public static class TweakDiscovery
{
    public static IReadOnlyList<IOptimization> DiscoverAll(Assembly? assembly = null)
    {
        assembly ??= typeof(TweakDiscovery).Assembly;
        var tweaks = new List<IOptimization>();
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsAbstract || type.IsInterface || !typeof(IOptimization).IsAssignableFrom(type)) continue;
            if (type.GetConstructor(Type.EmptyTypes) is null) continue;
            if (Activator.CreateInstance(type) is IOptimization tweak)
                tweaks.Add(tweak);
        }
        return tweaks
            .OrderBy(t => t.Category)
            .ThenBy(t => t.Risk)
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
