namespace AuroraTweaks.Core.Models;

/// <summary>How much care a tweak needs. Shown as a monochrome marker in the UI.</summary>
public enum RiskLevel
{
    Safe = 0,
    Moderate = 1,
    Risky = 2
}

/// <summary>Catalog categories. Pages group these, for example Gaming is a tag filter.</summary>
public enum TweakCategory
{
    Performance = 0,
    Network = 1,
    Power = 2,
    Debloat = 3,
    Services = 4,
    ScheduledTasks = 5,
    Gpu = 6,
    Privacy = 7,
    UserExperience = 8,
    Fortnite = 9
}

public enum ServiceStartupType
{
    Boot = 0,
    System = 1,
    Automatic = 2,
    AutomaticDelayed = 3,
    Manual = 4,
    Disabled = 5
}

public static class DomainExtensions
{
    public static string DisplayName(this TweakCategory category) => category switch
    {
        TweakCategory.Performance => "Performance",
        TweakCategory.Network => "Network",
        TweakCategory.Power => "Power",
        TweakCategory.Debloat => "Debloat",
        TweakCategory.Services => "Services",
        TweakCategory.ScheduledTasks => "Scheduled Tasks",
        TweakCategory.Gpu => "GPU",
        TweakCategory.Privacy => "Privacy & AI",
        TweakCategory.UserExperience => "User Experience",
        TweakCategory.Fortnite => "Fortnite",
        _ => category.ToString()
    };

    public static string DisplayName(this RiskLevel risk) => risk switch
    {
        RiskLevel.Safe => "Safe",
        RiskLevel.Moderate => "Moderate",
        RiskLevel.Risky => "Risky",
        _ => risk.ToString()
    };

    public static string DisplayName(this ServiceStartupType type) => type switch
    {
        ServiceStartupType.AutomaticDelayed => "Automatic (Delayed)",
        _ => type.ToString()
    };

    public static string ToScStartValue(this ServiceStartupType type) => type switch
    {
        ServiceStartupType.Boot => "boot",
        ServiceStartupType.System => "system",
        ServiceStartupType.Automatic => "auto",
        ServiceStartupType.AutomaticDelayed => "delayed-auto",
        ServiceStartupType.Manual => "demand",
        ServiceStartupType.Disabled => "disabled",
        _ => "demand"
    };

    public static bool TryParseServiceStartupType(string? text, out ServiceStartupType type)
    {
        type = ServiceStartupType.Manual;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var normalized = text.Trim();
        if (normalized.StartsWith("AUTO_START", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Automatic", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            type = ServiceStartupType.Automatic;
            return true;
        }
        if (normalized.StartsWith("DEMAND_START", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Manual", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("demand", StringComparison.OrdinalIgnoreCase))
        {
            type = ServiceStartupType.Manual;
            return true;
        }
        if (normalized.StartsWith("DISABLED", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("disabled", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("Disabled", StringComparison.OrdinalIgnoreCase))
        {
            type = ServiceStartupType.Disabled;
            return true;
        }
        if (normalized.StartsWith("BOOT_START", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("boot", StringComparison.OrdinalIgnoreCase))
        {
            type = ServiceStartupType.Boot;
            return true;
        }
        if (normalized.StartsWith("SYSTEM_START", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("system", StringComparison.OrdinalIgnoreCase))
        {
            type = ServiceStartupType.System;
            return true;
        }
        if (normalized.Equals("delayed-auto", StringComparison.OrdinalIgnoreCase))
        {
            type = ServiceStartupType.AutomaticDelayed;
            return true;
        }
        return Enum.TryParse(normalized, true, out type);
    }
}
