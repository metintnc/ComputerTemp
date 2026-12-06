using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace Temp;

public sealed class CircularProgressGauge : Control
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
    private float? value;
    private float maximum = 100;
    private Color? accentColor;
    private string subText = string.Empty;
    private Color subTextColor = Color.FromArgb(0xBD, 0xC8, 0xD1);
    private float criticalThreshold = 85F;
    private bool useTemperatureColors = true;
    private float ringThickness = 10F;

    public CircularProgressGauge()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        BackColor = Color.FromArgb(0x17, 0x1C, 0x20);
        ForeColor = Color.FromArgb(0xDE, 0xE3, 0xE8);
        TrackColor = Color.FromArgb(0x30, 0x35, 0x39);
        Caption = "Gauge";
        Unit = "%";
        Size = new Size(136, 136);
    }

    public float? Value
    {
        get => value;
        set
        {
            this.value = value is float number && float.IsFinite(number)
                ? Math.Clamp(number, 0, Maximum)
                : null;
            Invalidate();
        }
    }

    public float Maximum
    {
        get => maximum;
        set
        {
            maximum = value > 0 && float.IsFinite(value) ? value : 100;
            if (this.value is float current)
            {
                this.value = Math.Clamp(current, 0, maximum);
            }

            Invalidate();
        }
    }

    public string Caption { get; set; }

    public string Unit { get; set; }

    public Color TrackColor { get; set; }

    public Color? AccentColor
    {
        get => accentColor;
        set
        {
            accentColor = value;
            Invalidate();
        }
    }

    public string SubText
    {
        get => subText;
        set
        {
            subText = value ?? string.Empty;
            Invalidate();
        }
    }

    public Color SubTextColor
    {
        get => subTextColor;
        set
        {
            subTextColor = value;
            Invalidate();
        }
    }

    public float CriticalThreshold
    {
        get => criticalThreshold;
        set
        {
            criticalThreshold = float.IsFinite(value) ? value : 85F;
            Invalidate();
        }
    }

    public bool UseTemperatureColors
    {
        get => useTemperatureColors;
        set
        {
            useTemperatureColors = value;
            Invalidate();
        }
    }

    public float RingThickness
    {
        get => ringThickness;
        set
        {
            ringThickness = Math.Clamp(value, 4F, 18F);
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        e.Graphics.Clear(BackColor);

        float diameter = Math.Min(ClientSize.Width, ClientSize.Height) - RingThickness - 12F;
        if (diameter <= 16F)
        {
            return;
        }

        float left = (ClientSize.Width - diameter) / 2F;
        float top = (ClientSize.Height - diameter) / 2F;
        var bounds = new RectangleF(left, top, diameter, diameter);

        using var trackPen = new Pen(TrackColor, RingThickness)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        e.Graphics.DrawArc(trackPen, bounds, -90F, 360F);

        if (Value is float current)
        {
            float sweep = Math.Clamp(current / Maximum, 0F, 1F) * 360F;
            if (sweep > 0.5F)
            {
                using var progressPen = new Pen(GetProgressColor(current), RingThickness)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                e.Graphics.DrawArc(progressPen, bounds, -90F, sweep);
            }
        }

        string valueText = Value is float number
            ? $"{number.ToString("0.0", TurkishCulture)}{Unit}"
            : $"--{Unit}";
        string secondaryText = string.IsNullOrWhiteSpace(SubText) ? Caption : SubText;

        using var valueBrush = new SolidBrush(ForeColor);
        using var subBrush = new SolidBrush(SubTextColor);

        float centerY = ClientSize.Height / 2F;
        DrawCenteredText(
            e.Graphics,
            valueText,
            UiFonts.MonoLg,
            valueBrush,
            new RectangleF(4F, centerY - 22F, ClientSize.Width - 8F, 28F));
        DrawCenteredText(
            e.Graphics,
            secondaryText,
            UiFonts.BodySm,
            subBrush,
            new RectangleF(4F, centerY + 6F, ClientSize.Width - 8F, 20F));
    }

    private Color GetProgressColor(float current)
    {
        if (AccentColor is Color explicitColor)
        {
            return explicitColor;
        }

        if (!UseTemperatureColors)
        {
            return Color.FromArgb(0x8E, 0xD5, 0xFF);
        }

        if (current >= CriticalThreshold)
        {
            return ThemePalette.SemanticCritical;
        }

        return current >= 65F
            ? ThemePalette.SemanticWarning
            : ThemePalette.SemanticSuccess;
    }

    private static void DrawCenteredText(
        Graphics graphics,
        string text,
        Font font,
        Brush brush,
        RectangleF bounds)
    {
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        graphics.DrawString(text, font, brush, bounds, format);
    }
}
