using System.Drawing.Drawing2D;

namespace Temp;

public sealed class AnimatedCardPanel : Panel
{
    private Color borderColor = Color.FromArgb(0x3E, 0x48, 0x4F);
    private Color defaultBorderColor = Color.FromArgb(0x3E, 0x48, 0x4F);
    private Color parentSurfaceColor = Color.FromArgb(0x0F, 0x14, 0x18);
    private int cornerRadius = 16;
    private bool isHovered;

    public AnimatedCardPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        BackColor = NormalBackColor;
        BorderWidth = 1;
    }

    public Color BorderColor
    {
        get => borderColor;
        set
        {
            borderColor = value;
            Invalidate();
        }
    }

    public Color DefaultBorderColor
    {
        get => defaultBorderColor;
        set
        {
            defaultBorderColor = value;
            if (!PulseEnabled)
            {
                borderColor = value;
            }

            Invalidate();
        }
    }

    public Color ParentSurfaceColor
    {
        get => parentSurfaceColor;
        set
        {
            parentSurfaceColor = value;
            Invalidate();
        }
    }

    public int CornerRadius
    {
        get => cornerRadius;
        set
        {
            cornerRadius = Math.Max(0, value);
            Invalidate();
        }
    }

    public int BorderWidth { get; set; }

    public bool EnableHover { get; set; }

    public Color HoverBackColor { get; set; } = Color.FromArgb(0x25, 0x2B, 0x2E);

    public Color NormalBackColor { get; set; } = Color.FromArgb(0x17, 0x1C, 0x20);

    public Color PulseBorderColor { get; set; } = ThemePalette.SemanticCritical;

    public Color PulseFillColor { get; set; } = Color.FromArgb(0x34, 0x1E, 0x24);

    public bool PulseEnabled { get; private set; }

    public bool PulseVisible { get; private set; }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (EnableHover && !PulseEnabled)
        {
            isHovered = true;
            BackColor = HoverBackColor;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (isHovered)
        {
            isHovered = false;
            if (!PulseEnabled)
            {
                BackColor = NormalBackColor;
                Invalidate();
            }
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Paint parent background behind rounded corners, then anti-aliased rounded fill in OnPaint.
        e.Graphics.Clear(ParentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        Color fillColor = BackColor;
        int activeBorderWidth = PulseEnabled && PulseVisible ? Math.Max(BorderWidth, 2) : BorderWidth;
        float inset = activeBorderWidth > 0 ? activeBorderWidth / 2F : 0.5F;
        RectangleF bounds = new(
            inset,
            inset,
            Math.Max(1F, Width - activeBorderWidth - 1F),
            Math.Max(1F, Height - activeBorderWidth - 1F));

        if (CornerRadius > 0)
        {
            using GraphicsPath path = CreateRoundedPath(bounds, CornerRadius);
            using var fillBrush = new SolidBrush(fillColor);
            e.Graphics.FillPath(fillBrush, path);

            if (BorderColor != Color.Transparent && activeBorderWidth > 0)
            {
                using var pen = new Pen(BorderColor, activeBorderWidth);
                e.Graphics.DrawPath(pen, path);
            }
        }
        else
        {
            using var fillBrush = new SolidBrush(fillColor);
            e.Graphics.FillRectangle(fillBrush, ClientRectangle);
            if (BorderColor != Color.Transparent && activeBorderWidth > 0)
            {
                using var pen = new Pen(BorderColor, activeBorderWidth);
                e.Graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
            }
        }
    }

    public void SetPulse(bool enabled, bool visible)
    {
        if (PulseEnabled == enabled && PulseVisible == visible)
        {
            return;
        }

        PulseEnabled = enabled;
        PulseVisible = visible;
        BorderColor = enabled && visible
            ? PulseBorderColor
            : DefaultBorderColor;

        if (enabled)
        {
            BackColor = visible ? PulseFillColor : NormalBackColor;
        }
        else
        {
            BackColor = isHovered && EnableHover ? HoverBackColor : NormalBackColor;
        }

        Invalidate();
    }

    public static GraphicsPath CreateRoundedPath(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2F, Math.Min(bounds.Width, bounds.Height));
        if (diameter <= 0.5F)
        {
            path.AddRectangle(bounds);
            return path;
        }

        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
