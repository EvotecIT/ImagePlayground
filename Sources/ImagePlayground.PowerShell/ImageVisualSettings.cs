using ChartForgeX;
using ChartForgeX.Composition;
using ChartForgeX.Terminal;
using ChartForgeX.VisualBlocks;

namespace ImagePlayground.PowerShell;

/// <summary>Light and dark modes accepted by image and story cmdlets.</summary>
public enum ImageThemeMode {
    /// <summary>Use the light token set.</summary>
    Light,

    /// <summary>Use the dark token set.</summary>
    Dark
}

/// <summary>Semantic status names accepted by visual cmdlets.</summary>
public enum ImageVisualStatus {
    /// <summary>No semantic status.</summary>
    None,
    /// <summary>Neutral informational status.</summary>
    Neutral,
    /// <summary>Positive or healthy status.</summary>
    Positive,
    /// <summary>Warning or attention status.</summary>
    Warning,
    /// <summary>Negative or failed status.</summary>
    Negative,
    /// <summary>Informational status.</summary>
    Info
}

/// <summary>Built-in icons accepted by metric cards.</summary>
public enum ImageMetricCardIcon {
    /// <summary>Do not render an icon.</summary>
    None,
    /// <summary>Food or intake icon.</summary>
    ForkKnife,
    /// <summary>Heat, burn, or activity icon.</summary>
    Flame,
    /// <summary>Energy, activity, or alert icon.</summary>
    Lightning,
    /// <summary>Water, hydration, or liquid icon.</summary>
    Droplet,
    /// <summary>Walking, running, or movement icon.</summary>
    Runner,
    /// <summary>Cycling or bike activity icon.</summary>
    Bicycle,
    /// <summary>Person, member, owner, or user icon.</summary>
    Person
}

/// <summary>Text or vector icon choices accepted by canvas information tiles.</summary>
public enum ImageCanvasIconKind {
    /// <summary>Render the tile icon as text.</summary>
    Text,
    /// <summary>Render a computer monitor icon.</summary>
    Computer,
    /// <summary>Render a network/globe icon.</summary>
    Network,
    /// <summary>Render an operating system/window icon.</summary>
    OperatingSystem,
    /// <summary>Render a processor icon.</summary>
    Cpu,
    /// <summary>Render a memory module icon.</summary>
    Memory,
    /// <summary>Render a user icon.</summary>
    User,
    /// <summary>Render a domain/building icon.</summary>
    Domain,
    /// <summary>Render a terminal prompt icon.</summary>
    Terminal,
    /// <summary>Render a storage cylinder icon.</summary>
    Storage,
    /// <summary>Render a shield icon.</summary>
    Shield
}

/// <summary>Styles accepted for terminal story output.</summary>
public enum ImageConsoleTextTone {
    /// <summary>Normal output.</summary>
    Default,
    /// <summary>Subdued output.</summary>
    Muted,
    /// <summary>Accent output.</summary>
    Accent,
    /// <summary>Successful output.</summary>
    Success,
    /// <summary>Warning output.</summary>
    Warning,
    /// <summary>Error output.</summary>
    Error
}

/// <summary>Built-in terminal icons retained on console story steps.</summary>
public enum ImageConsoleTabIcon {
    /// <summary>Generic terminal icon.</summary>
    Terminal,
    /// <summary>Modern PowerShell icon.</summary>
    PowerShell,
    /// <summary>Windows PowerShell icon.</summary>
    WindowsPowerShell,
    /// <summary>POSIX shell icon.</summary>
    Bash,
    /// <summary>Ubuntu icon.</summary>
    Ubuntu,
    /// <summary>Windows command prompt icon.</summary>
    CommandPrompt,
    /// <summary>No icon.</summary>
    None
}

internal static class ImageVisualSettings {
    internal static ThemeMode ToChartThemeMode(this ImageThemeMode mode) =>
        mode == ImageThemeMode.Dark ? ThemeMode.Dark : ThemeMode.Light;

    internal static Tone ToChartTone(this ImageVisualStatus status) => status switch {
        ImageVisualStatus.Neutral => Tone.Neutral,
        ImageVisualStatus.Positive => Tone.Success,
        ImageVisualStatus.Warning => Tone.Warning,
        ImageVisualStatus.Negative => Tone.Danger,
        ImageVisualStatus.Info => Tone.Info,
        _ => Tone.None
    };

    internal static Tone ToChartTone(this ImageConsoleTextTone tone) => tone switch {
        ImageConsoleTextTone.Muted => Tone.Muted,
        ImageConsoleTextTone.Accent => Tone.Info,
        ImageConsoleTextTone.Success => Tone.Success,
        ImageConsoleTextTone.Warning => Tone.Warning,
        ImageConsoleTextTone.Error => Tone.Danger,
        _ => Tone.None
    };

    internal static Icon ToChartIcon(this ImageMetricCardIcon icon) => icon switch {
        ImageMetricCardIcon.ForkKnife => MetricCardIcons.ForkKnife,
        ImageMetricCardIcon.Flame => MetricCardIcons.Flame,
        ImageMetricCardIcon.Lightning => MetricCardIcons.Lightning,
        ImageMetricCardIcon.Droplet => MetricCardIcons.Droplet,
        ImageMetricCardIcon.Runner => MetricCardIcons.Runner,
        ImageMetricCardIcon.Bicycle => MetricCardIcons.Bicycle,
        ImageMetricCardIcon.Person => MetricCardIcons.Person,
        _ => Icon.None
    };

    internal static Icon ToChartIcon(this ImageCanvasIconKind icon) => icon switch {
        ImageCanvasIconKind.Computer => VisualCanvasIcons.Computer,
        ImageCanvasIconKind.Network => VisualCanvasIcons.Network,
        ImageCanvasIconKind.OperatingSystem => VisualCanvasIcons.OperatingSystem,
        ImageCanvasIconKind.Cpu => VisualCanvasIcons.Cpu,
        ImageCanvasIconKind.Memory => VisualCanvasIcons.Memory,
        ImageCanvasIconKind.User => VisualCanvasIcons.User,
        ImageCanvasIconKind.Domain => VisualCanvasIcons.Domain,
        ImageCanvasIconKind.Terminal => VisualCanvasIcons.Terminal,
        ImageCanvasIconKind.Storage => VisualCanvasIcons.Storage,
        ImageCanvasIconKind.Shield => VisualCanvasIcons.Shield,
        _ => Icon.None
    };

    internal static Icon ToChartIcon(this ImageConsoleTabIcon icon) => icon switch {
        ImageConsoleTabIcon.Terminal => TerminalTabIcons.Terminal,
        ImageConsoleTabIcon.PowerShell => TerminalTabIcons.PowerShell,
        ImageConsoleTabIcon.WindowsPowerShell => TerminalTabIcons.WindowsPowerShell,
        ImageConsoleTabIcon.Bash => TerminalTabIcons.Bash,
        ImageConsoleTabIcon.Ubuntu => TerminalTabIcons.Ubuntu,
        ImageConsoleTabIcon.CommandPrompt => TerminalTabIcons.CommandPrompt,
        _ => Icon.None
    };
}
