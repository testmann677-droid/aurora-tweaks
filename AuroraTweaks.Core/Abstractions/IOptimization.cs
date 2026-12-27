using Microsoft.Win32;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Abstractions;

/// <summary>Contract for every tweak. Tweak classes extend BaseOptimization.</summary>
public interface IOptimization
{
    /// <summary>Stable GUID derived from <see cref="Key"/>. Used as the revert file name.</summary>
    string Id { get; }

    /// <summary>Stable, unique, lowercase dot-separated slug, for example "perf.disable-game-dvr".</summary>
    string Key { get; }

    string Name { get; }
    string ShortDescription { get; }

    /// <summary>Exact registry path/value, service, task, package, or shell command the tweak changes.</summary>
    string Details { get; }

    TweakCategory Category { get; }
    RiskLevel Risk { get; }
    IReadOnlyList<string> Tags { get; }
    bool RequiresReboot { get; }

    /// <summary>Plain-English warning shown for Moderate and Risky tweaks.</summary>
    string? RiskNote { get; }

    /// <summary>Optional condition. Conditions fail open when host data is unknown or evaluation errors.</summary>
    TweakCondition? Condition { get; }

    string? ConditionDescription { get; }

    /// <summary>Immutable UI-facing description of this tweak.</summary>
    TweakInfo GetInfo();

    Task<TweakState> GetStateAsync(CancellationToken ct = default);
    Task<ApplyResult> ApplyAsync(CancellationToken ct = default);
    Task<ApplyResult> RevertAsync(CancellationToken ct = default);
}

/// <summary>Persistence for revert records.</summary>
public interface IRevertStore
{
    Task SaveAsync(RevertRecord record, CancellationToken ct = default);
    Task<RevertRecord?> GetAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<RevertRecord>> GetAllAsync(CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task<bool> ExistsAsync(string id, CancellationToken ct = default);
}

/// <summary>Low-level Windows registry access. Tests replace the backend with an in-memory store.</summary>
public interface IRegistryBackend
{
    RegistryValueSnapshot GetValue(RegistryHive hive, string subKeyPath, string valueName);
    void SetValue(RegistryHive hive, string subKeyPath, string valueName, object value, RegistryValueKind kind);
    void DeleteValue(RegistryHive hive, string subKeyPath, string valueName);
    bool KeyExists(RegistryHive hive, string subKeyPath);
}
