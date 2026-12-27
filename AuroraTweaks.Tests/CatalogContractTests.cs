using AuroraTweaks.Core.Engine;
using AuroraTweaks.Core.Models;

namespace AuroraTweaks.Tests;

/// <summary>Catalog-wide guard rails for the shipped tweak set.</summary>
public sealed class CatalogContractTests
{
    private static IReadOnlyList<AuroraTweaks.Core.Abstractions.IOptimization> Discover() => TweakDiscovery.DiscoverAll();

    [Fact]
    public void Catalog_has_at_least_150_distinct_tweaks()
    {
        var tweaks = Discover();
        Assert.True(tweaks.Count >= 150, $"Expected at least 150 tweaks, found {tweaks.Count}.");
    }

    [Fact]
    public void Catalog_meets_category_minimums()
    {
        var tweaks = Discover();
        var minimums = new Dictionary<TweakCategory, int>
        {
            [TweakCategory.Performance] = 35,
            [TweakCategory.Network] = 25,
            [TweakCategory.Power] = 15,
            [TweakCategory.Debloat] = 30,
            [TweakCategory.Services] = 20,
            [TweakCategory.ScheduledTasks] = 10,
            [TweakCategory.Gpu] = 12,
            [TweakCategory.Privacy] = 15,
            [TweakCategory.UserExperience] = 10,
            [TweakCategory.Fortnite] = 8
        };

        var counts = tweaks.GroupBy(t => t.Category).ToDictionary(g => g.Key, g => g.Count());
        var summary = string.Join(", ", Enum.GetValues<TweakCategory>().Select(c => $"{c.DisplayName()}={counts.GetValueOrDefault(c)}"));
        var missing = minimums.Where(kv => counts.GetValueOrDefault(kv.Key) < kv.Value)
            .Select(kv => $"{kv.Key.DisplayName()}: {counts.GetValueOrDefault(kv.Key)} < {kv.Value}")
            .ToList();

        Assert.True(missing.Count == 0, $"Category minimums not met ({string.Join("; ", missing)}). Counts: {summary}. Total: {tweaks.Count}.");
    }

    [Fact]
    public void Tweaks_have_unique_keys_and_guids()
    {
        var tweaks = Discover();
        var duplicateKeys = tweaks.GroupBy(t => t.Key, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        var duplicateIds = tweaks.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        var badIds = tweaks.Where(t => !Guid.TryParse(t.Id, out _)).Select(t => $"{t.Key}={t.Id}").ToList();

        Assert.True(duplicateKeys.Count == 0, "Duplicate keys: " + string.Join(", ", duplicateKeys));
        Assert.True(duplicateIds.Count == 0, "Duplicate ids: " + string.Join(", ", duplicateIds));
        Assert.True(badIds.Count == 0, "Invalid GUID ids: " + string.Join(", ", badIds));
        Assert.True(tweaks.All(t => t.Id != Guid.Empty.ToString("D")), "A tweak has the empty GUID as its id.");
        Assert.All(tweaks, t => Assert.False(string.IsNullOrWhiteSpace(t.Key), "A tweak has an empty key."));
    }

    [Fact]
    public void Every_tweak_has_required_metadata_and_risky_notes()
    {
        var tweaks = Discover();
        var problems = new List<string>();
        foreach (var t in tweaks)
        {
            if (string.IsNullOrWhiteSpace(t.Name)) problems.Add($"{t.Key}: empty Name");
            if (string.IsNullOrWhiteSpace(t.ShortDescription)) problems.Add($"{t.Key}: empty ShortDescription");
            if (string.IsNullOrWhiteSpace(t.Details) || t.Details.Trim().Length < 15) problems.Add($"{t.Key}: Details shorter than 15 characters");
            if (t.Tags.Count == 0) problems.Add($"{t.Key}: no tags");
            if (t.Risk == RiskLevel.Risky && string.IsNullOrWhiteSpace(t.RiskNote)) problems.Add($"{t.Key}: Risky tweak has no RiskNote");
            if (string.IsNullOrWhiteSpace(t.ConditionDescription) == false && t.Condition is null) problems.Add($"{t.Key}: condition description without condition");
            if (t.Condition is not null && string.IsNullOrWhiteSpace(t.Condition.Description)) problems.Add($"{t.Key}: condition without description");
        }

        Assert.True(problems.Count == 0, $"{problems.Count} metadata problem(s): " + string.Join("; ", problems));
    }

    [Fact]
    public void Catalog_covers_gaming_and_the_aurora_powerplan()
    {
        var tweaks = Discover();
        var gaming = tweaks.Where(t => t.Tags.Any(tag => tag.Equals("Gaming", StringComparison.OrdinalIgnoreCase))).ToList();
        Assert.True(gaming.Count >= 10, $"Expected at least 10 Gaming-tagged tweaks, found {gaming.Count}.");

        var aurora = tweaks.Where(t => t.Key.Equals("power.aurora-powerplan", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Single(aurora);
        Assert.Contains("Aurora PowerPlan", aurora[0].Name, StringComparison.Ordinal);
        Assert.Equal(TweakCategory.Power, aurora[0].Category);
    }

    [Fact]
    public void Tweak_ids_are_deterministic_across_discovery_calls()
    {
        var first = Discover().ToDictionary(t => t.Key, t => t.Id, StringComparer.OrdinalIgnoreCase);
        var second = Discover().ToDictionary(t => t.Key, t => t.Id, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(first.Count, second.Count);
        Assert.All(first, kv => Assert.Equal(kv.Value, second[kv.Key]));
    }

}
