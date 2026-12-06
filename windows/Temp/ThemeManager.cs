using System.Drawing.Text;
using System.Windows.Forms.DataVisualization.Charting;

namespace Temp;

public enum ThemeMode
{
    Light,
    Dark
}

public sealed record ThemePalette(
    ThemeMode Mode,
    Color Surface,
    Color SurfaceLowest,
    Color SurfaceLow,
    Color SurfaceContainer,
    Color SurfaceHigh,
    Color SurfaceHighest,
    Color OnSurface,
    Color OnSurfaceVariant,
    Color Outline,
    Color OutlineVariant,
    Color Primary,
    Color OnPrimary,
    Color Success,
    Color OnSuccess,
    Color Warning,
    Color OnWarning,
    Color Critical,
    Color OnCritical)
{
    public static Color SemanticSuccess => Color.FromArgb(0x34, 0xD3, 0x99);
    public static Color SemanticOnSuccess => Color.FromArgb(0x02, 0x2C, 0x22);
    public static Color SemanticWarning => Color.FromArgb(0xFB, 0x92, 0x3C);
    public static Color SemanticOnWarning => Color.FromArgb(0x43, 0x14, 0x07);
    public static Color SemanticCritical => Color.FromArgb(0xF8, 0x71, 0x71);
    public static Color SemanticOnCritical => Color.FromArgb(0x45, 0x0A, 0x0A);

    public static ThemePalette Light => new(
        ThemeMode.Light,
        Surface: Color.FromArgb(0xF5, 0xFA, 0xFF),
        SurfaceLowest: Color.FromArgb(0xFF, 0xFF, 0xFF),
        SurfaceLow: Color.FromArgb(0xEF, 0xF4, 0xF9),
        SurfaceContainer: Color.FromArgb(0xEA, 0xEE, 0xF3),
        SurfaceHigh: Color.FromArgb(0xE4, 0xE9, 0xEE),
        SurfaceHighest: Color.FromArgb(0xDE, 0xE3, 0xE8),
        OnSurface: Color.FromArgb(0x17, 0x1C, 0x20),
        OnSurfaceVariant: Color.FromArgb(0x3E, 0x48, 0x4F),
        Outline: Color.FromArgb(0x6E, 0x79, 0x80),
        OutlineVariant: Color.FromArgb(0xBD, 0xC8, 0xD1),
        Primary: Color.FromArgb(0x00, 0x66, 0x8A),
        OnPrimary: Color.FromArgb(0xFF, 0xFF, 0xFF),
        Success: SemanticSuccess,
        OnSuccess: SemanticOnSuccess,
        Warning: SemanticWarning,
        OnWarning: SemanticOnWarning,
        Critical: SemanticCritical,
        OnCritical: SemanticOnCritical);

    public static ThemePalette Dark => new(
        ThemeMode.Dark,
        Surface: Color.FromArgb(0x0F, 0x14, 0x18),
        SurfaceLowest: Color.FromArgb(0x0A, 0x0F, 0x12),
        SurfaceLow: Color.FromArgb(0x17, 0x1C, 0x20),
        SurfaceContainer: Color.FromArgb(0x1B, 0x20, 0x24),
        SurfaceHigh: Color.FromArgb(0x25, 0x2B, 0x2E),
        SurfaceHighest: Color.FromArgb(0x30, 0x35, 0x39),
        OnSurface: Color.FromArgb(0xDE, 0xE3, 0xE8),
        OnSurfaceVariant: Color.FromArgb(0xBD, 0xC8, 0xD1),
        Outline: Color.FromArgb(0x87, 0x92, 0x9A),
        OutlineVariant: Color.FromArgb(0x3E, 0x48, 0x4F),
        Primary: Color.FromArgb(0x8E, 0xD5, 0xFF),
        OnPrimary: Color.FromArgb(0x00, 0x35, 0x4A),
        Success: SemanticSuccess,
        OnSuccess: SemanticOnSuccess,
        Warning: SemanticWarning,
        OnWarning: SemanticOnWarning,
        Critical: SemanticCritical,
        OnCritical: SemanticOnCritical);

    public static ThemePalette Get(ThemeMode mode) =>
        mode == ThemeMode.Dark ? Dark : Light;

    public static Color Blend(Color foreground, Color background, float alpha)
    {
        float clamped = Math.Clamp(alpha, 0F, 1F);
        int r = (int)Math.Round(foreground.R * clamped + background.R * (1F - clamped));
        int g = (int)Math.Round(foreground.G * clamped + background.G * (1F - clamped));
        int b = (int)Math.Round(foreground.B * clamped + background.B * (1F - clamped));
        return Color.FromArgb(255, Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
    }
}

public static class UiFonts
{
    private static readonly string uiFamily = DetectFontFamily("Segoe UI Variable Text", "Segoe UI");
    private static readonly string displayFamily = DetectFontFamily("Segoe UI Variable Display", "Segoe UI");
    private static readonly string monoFamily = DetectFontFamily("Cascadia Mono", "Consolas");

    public static Font HeadlineLg { get; } = new(displayFamily, 18F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font HeadlineMd { get; } = new(displayFamily, 13.5F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font TitleMd { get; } = new(uiFamily, 11.25F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font BodyMd { get; } = new(uiFamily, 10.25F, FontStyle.Regular, GraphicsUnit.Point);
    public static Font BodySm { get; } = new(uiFamily, 9F, FontStyle.Regular, GraphicsUnit.Point);
    public static Font LabelLg { get; } = new(uiFamily, 10F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font LabelSm { get; } = new(uiFamily, 8.25F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font MonoLg { get; } = new(monoFamily, 18.5F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font MonoMd { get; } = new(monoFamily, 11.5F, FontStyle.Bold, GraphicsUnit.Point);
    public static Font MonoSm { get; } = new(monoFamily, 9.75F, FontStyle.Regular, GraphicsUnit.Point);

    private static string DetectFontFamily(string preferred, string fallback)
    {
        try
        {
            using var installed = new InstalledFontCollection();
            foreach (FontFamily family in installed.Families)
            {
                if (string.Equals(family.Name, preferred, StringComparison.OrdinalIgnoreCase))
                {
                    return family.Name;
                }
            }
        }
        catch
        {
            // Fall back cleanly if font enumeration is unavailable.
        }

        return fallback;
    }
}

public static class ThemeManager
{
    public static void Apply(Control root, ThemeMode mode)
    {
        ThemePalette palette = ThemePalette.Get(mode);
        root.BackColor = palette.Surface;
        root.ForeColor = palette.OnSurface;
        ApplyControl(root, palette);
    }

    private static void ApplyControl(Control control, ThemePalette palette)
    {
        if (control is Form)
        {
            control.BackColor = palette.Surface;
            control.ForeColor = palette.OnSurface;
        }
        else if (control is AnimatedCardPanel card)
        {
            card.NormalBackColor = palette.SurfaceLow;
            card.HoverBackColor = palette.SurfaceHigh;
            card.DefaultBorderColor = palette.OutlineVariant;
            card.PulseBorderColor = palette.Critical;
            card.PulseFillColor = ThemePalette.Blend(palette.Critical, card.NormalBackColor, 0.14F);
            card.ParentSurfaceColor = control.Parent?.BackColor ?? palette.Surface;
            if (!card.PulseEnabled)
            {
                card.BackColor = card.NormalBackColor;
                card.BorderColor = card.DefaultBorderColor;
            }

            card.Invalidate();
        }
        else if (control is CircularProgressGauge gauge)
        {
            gauge.BackColor = control.Parent?.BackColor ?? palette.SurfaceLow;
            gauge.ForeColor = palette.OnSurface;
            gauge.SubTextColor = palette.OnSurfaceVariant;
            gauge.TrackColor = palette.SurfaceHighest;
            gauge.Invalidate();
        }
        else if (control is NumericUpDown numericUpDown)
        {
            numericUpDown.BackColor = palette.SurfaceContainer;
            numericUpDown.ForeColor = palette.OnSurface;
        }
        else if (control is Chart chart)
        {
            ApplyChartPalette(chart, palette);
        }

        foreach (Control child in control.Controls)
        {
            ApplyControl(child, palette);
        }
    }

    public static void ApplyChartPalette(Chart chart, ThemePalette palette)
    {
        chart.BackColor = palette.SurfaceLow;
        foreach (ChartArea area in chart.ChartAreas)
        {
            area.BackColor = palette.SurfaceContainer;
            area.BackSecondaryColor = palette.SurfaceLow;
            area.BackGradientStyle = GradientStyle.None;
            area.BorderColor = palette.OutlineVariant;
            area.BorderDashStyle = ChartDashStyle.Solid;
            area.BorderWidth = 1;
            area.AxisX.LabelStyle.ForeColor = palette.OnSurfaceVariant;
            area.AxisY.LabelStyle.ForeColor = palette.OnSurfaceVariant;
            area.AxisX.TitleForeColor = palette.OnSurfaceVariant;
            area.AxisY.TitleForeColor = palette.OnSurfaceVariant;
            area.AxisX.LineColor = palette.OutlineVariant;
            area.AxisY.LineColor = palette.OutlineVariant;
            area.AxisX.MajorTickMark.LineColor = palette.OutlineVariant;
            area.AxisY.MajorTickMark.LineColor = palette.OutlineVariant;
            area.AxisX.MajorGrid.LineColor = ThemePalette.Blend(palette.OutlineVariant, palette.SurfaceContainer, 0.5F);
            area.AxisY.MajorGrid.LineColor = ThemePalette.Blend(palette.OutlineVariant, palette.SurfaceContainer, 0.5F);
        }

        foreach (Legend legend in chart.Legends)
        {
            legend.BackColor = palette.SurfaceLow;
            legend.ForeColor = palette.OnSurfaceVariant;
        }

        foreach (Title title in chart.Titles)
        {
            title.ForeColor = palette.OnSurface;
        }
    }
}
