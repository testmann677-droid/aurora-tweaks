using AuroraTweaks.Core.Abstractions;
using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Core.Catalog;

/// <summary>
/// One ad-hoc AppX removal request from the Debloat checklist. It is not discovered by reflection
/// (no parameterless constructor); the checklist creates it per removal so the change gets a
/// normal revert record, a change-log entry, and coverage by Revert All.
/// </summary>
public sealed class AppxChecklistRemovalTweak : BaseOptimization
{
    public const string KeyPrefix = "debloat.checklist-";

    private readonly string _key;
    private readonly string _name;
    private readonly IReadOnlyList<string> _packages;
    private readonly bool _includeProvisioned;

    public AppxChecklistRemovalTweak(string key, string name, IReadOnlyList<string> packages, bool includeProvisioned)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Key is required.", nameof(key));
        _key = key;
        _name = string.IsNullOrWhiteSpace(name) ? "Remove selected AppX packages" : name;
        _packages = packages?.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? [];
        _includeProvisioned = includeProvisioned;
    }

    public override string Key => _key;
    public override string Name => _name;
    public override string ShortDescription => "Removes AppX packages selected on the Debloat checklist, with a revert record for each removal.";
    public override string Details =>
        "PowerShell: Get-AppxPackage -Name <selected> | Remove-AppxPackage" + (_includeProvisioned ? " and Remove-AppxProvisionedPackage -Online" : "") + "\n" +
        "Packages: " + string.Join(", ", _packages) + "\n" +
        "Revert runs: Add-AppxPackage -Register <saved InstallLocation>\\AppxManifest.xml -DisableDevelopmentMode";
    public override TweakCategory Category => TweakCategory.Debloat;
    public override RiskLevel Risk => RiskLevel.Moderate;
    public override IReadOnlyList<string> Tags => ["Debloat", "AppX", "Checklist"];
    public override string? RiskNote =>
        "App removal is reversible for the current user while the package files remain. Provisioned copies cannot always be restored offline; reinstall those apps from Microsoft Store if needed.";

    protected override async Task ApplyCoreAsync(ApplyContext ctx, CancellationToken ct)
    {
        if (_packages.Count == 0)
            throw new InvalidOperationException("No packages were selected.");

        // Capture install locations and write them to revert data before the first removal.
        var manifests = await ctx.Appx.CaptureManifestsAsync(_packages, ct).ConfigureAwait(false);
        await ctx.SetDataAsync("manifests", manifests, ct).ConfigureAwait(false);
        await ctx.SetDataAsync("provisioned", _includeProvisioned ? "true" : "false", ct).ConfigureAwait(false);
        await ctx.SetDataAsync("packages", string.Join("|", _packages), ct).ConfigureAwait(false);

        if (!await ctx.Appx.RemoveInstalledAsync(_packages, ct).ConfigureAwait(false))
            throw new InvalidOperationException("Windows reported an error while removing the selected packages.");

        if (_includeProvisioned && !await ctx.Appx.RemoveProvisionedAsync(_packages, ct).ConfigureAwait(false))
            throw new InvalidOperationException("Installed copies were removed, but removing provisioned copies failed.");
    }

    protected override async Task RevertCoreAsync(ApplyContext ctx, RevertRecord record, CancellationToken ct)
    {
        if (!record.Data.TryGetValue("manifests", out var manifests) || string.IsNullOrWhiteSpace(manifests))
            throw new InvalidOperationException("No package manifest backup exists for this removal. Reinstall these apps from Microsoft Store.");

        var restored = await ctx.Appx.RestoreFromManifestsAsync(manifests, ct).ConfigureAwait(false);
        if (!restored)
            throw new InvalidOperationException("No package install location was saved, or re-registration failed. Reinstall these apps from Microsoft Store.");
    }

    /// <summary>Rebuilds a checklist removal from its revert record so Revert All can restore it.</summary>
    public static IOptimization? TryRehydrate(RevertRecord record)
    {
        if (record is null || !record.Key.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase)) return null;
        var provisioned = record.Data.TryGetValue("provisioned", out var value) && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        return new AppxChecklistRemovalTweak(record.Key, record.Name, [], provisioned);
    }
}
