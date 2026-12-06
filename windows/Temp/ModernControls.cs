using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Temp;

public enum VectorGlyphKind
{
    Monitoring,
    Dashboard,
    ShowChart,
    PauseCircle,
    PlayCircle,
    Download,
    Thermostat,
    CpuChip,
    Speed,
    MemoryRam,
    HardDrive,
    Minimize,
    Maximize,
    Restore,
    Close
}

public static class VectorGlyphs
{
    public static void Draw(Graphics g, VectorGlyphKind kind, RectangleF bounds, Color color)
    {
        if (bounds.Width <= 2F || bounds.Height <= 2F)
        {
            return;
        }

        SmoothingMode previousSmoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float s = Math.Min(bounds.Width, bounds.Height);
        float x = bounds.X + (bounds.Width - s) / 2F;
        float y = bounds.Y + (bounds.Height - s) / 2F;
        float stroke = Math.Max(1.4F, s * 0.095F);

        using var pen = new Pen(color, stroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new SolidBrush(color);

        switch (kind)
        {
            case VectorGlyphKind.Monitoring:
            {
                RectangleF frame = new(x + s * 0.10F, y + s * 0.14F, s * 0.80F, s * 0.72F);
                using GraphicsPath framePath = AnimatedCardPanel.CreateRoundedPath(frame, s * 0.12F);
                g.DrawPath(pen, framePath);
                PointF[] wave =
                {
                    new(x + s * 0.18F, y + s * 0.54F),
                    new(x + s * 0.34F, y + s * 0.54F),
                    new(x + s * 0.44F, y + s * 0.33F),
                    new(x + s * 0.56F, y + s * 0.67F),
                    new(x + s * 0.67F, y + s * 0.46F),
                    new(x + s * 0.82F, y + s * 0.46F)
                };
                g.DrawLines(pen, wave);
                break;
            }
            case VectorGlyphKind.Dashboard:
            {
                float gap = s * 0.08F;
                float cellW = (s * 0.76F - gap) / 2F;
                float left = x + s * 0.12F;
                float top = y + s * 0.12F;
                DrawRoundedRect(g, pen, new RectangleF(left, top, cellW, s * 0.42F), s * 0.08F);
                DrawRoundedRect(g, pen, new RectangleF(left + cellW + gap, top, cellW, s * 0.26F), s * 0.08F);
                DrawRoundedRect(g, pen, new RectangleF(left, top + s * 0.42F + gap, cellW, s * 0.26F), s * 0.08F);
                DrawRoundedRect(g, pen, new RectangleF(left + cellW + gap, top + s * 0.26F + gap, cellW, s * 0.42F), s * 0.08F);
                break;
            }
            case VectorGlyphKind.ShowChart:
            {
                PointF[] line =
                {
                    new(x + s * 0.14F, y + s * 0.72F),
                    new(x + s * 0.38F, y + s * 0.44F),
                    new(x + s * 0.57F, y + s * 0.58F),
                    new(x + s * 0.86F, y + s * 0.24F)
                };
                g.DrawLines(pen, line);
                float r = s * 0.06F;
                foreach (PointF pt in line)
                {
                    g.FillEllipse(brush, pt.X - r, pt.Y - r, r * 2F, r * 2F);
                }
                break;
            }
            case VectorGlyphKind.PauseCircle:
            {
                RectangleF circle = new(x + s * 0.10F, y + s * 0.10F, s * 0.80F, s * 0.80F);
                g.DrawEllipse(pen, circle);
                g.DrawLine(pen, x + s * 0.41F, y + s * 0.34F, x + s * 0.41F, y + s * 0.66F);
                g.DrawLine(pen, x + s * 0.59F, y + s * 0.34F, x + s * 0.59F, y + s * 0.66F);
                break;
            }
            case VectorGlyphKind.PlayCircle:
            {
                RectangleF circle = new(x + s * 0.10F, y + s * 0.10F, s * 0.80F, s * 0.80F);
                g.DrawEllipse(pen, circle);
                PointF[] tri =
                {
                    new(x + s * 0.42F, y + s * 0.33F),
                    new(x + s * 0.68F, y + s * 0.50F),
                    new(x + s * 0.42F, y + s * 0.67F)
                };
                g.FillPolygon(brush, tri);
                break;
            }
            case VectorGlyphKind.Download:
            {
                float cx = x + s * 0.50F;
                g.DrawLine(pen, cx, y + s * 0.16F, cx, y + s * 0.62F);
                g.DrawLine(pen, cx - s * 0.17F, y + s * 0.46F, cx, y + s * 0.63F);
                g.DrawLine(pen, cx + s * 0.17F, y + s * 0.46F, cx, y + s * 0.63F);
                PointF[] tray =
                {
                    new(x + s * 0.18F, y + s * 0.66F),
                    new(x + s * 0.18F, y + s * 0.82F),
                    new(x + s * 0.82F, y + s * 0.82F),
                    new(x + s * 0.82F, y + s * 0.66F)
                };
                g.DrawLines(pen, tray);
                break;
            }
            case VectorGlyphKind.Thermostat:
            {
                float cx = x + s * 0.50F;
                RectangleF bulb = new(cx - s * 0.16F, y + s * 0.56F, s * 0.32F, s * 0.32F);
                RectangleF stem = new(cx - s * 0.08F, y + s * 0.12F, s * 0.16F, s * 0.48F);
                DrawRoundedRect(g, pen, stem, s * 0.08F);
                g.DrawEllipse(pen, bulb);
                g.FillEllipse(brush, cx - s * 0.08F, y + s * 0.64F, s * 0.16F, s * 0.16F);
                g.DrawLine(pen, cx, y + s * 0.35F, cx, y + s * 0.68F);
                break;
            }
            case VectorGlyphKind.CpuChip:
            {
                RectangleF outer = new(x + s * 0.24F, y + s * 0.24F, s * 0.52F, s * 0.52F);
                RectangleF inner = new(x + s * 0.38F, y + s * 0.38F, s * 0.24F, s * 0.24F);
                DrawRoundedRect(g, pen, outer, s * 0.08F);
                DrawRoundedRect(g, pen, inner, s * 0.04F);
                float[] offsets = { 0.36F, 0.50F, 0.64F };
                foreach (float o in offsets)
                {
                    g.DrawLine(pen, x + s * o, y + s * 0.12F, x + s * o, y + s * 0.24F);
                    g.DrawLine(pen, x + s * o, y + s * 0.76F, x + s * o, y + s * 0.88F);
                    g.DrawLine(pen, x + s * 0.12F, y + s * o, x + s * 0.24F, y + s * o);
                    g.DrawLine(pen, x + s * 0.76F, y + s * o, x + s * 0.88F, y + s * o);
                }
                break;
            }
            case VectorGlyphKind.Speed:
            {
                RectangleF arcRect = new(x + s * 0.12F, y + s * 0.18F, s * 0.76F, s * 0.76F);
                g.DrawArc(pen, arcRect, 175F, 190F);
                float cx = x + s * 0.50F;
                float cy = y + s * 0.62F;
                g.DrawLine(pen, cx, cy, x + s * 0.71F, y + s * 0.39F);
                g.FillEllipse(brush, cx - s * 0.07F, cy - s * 0.07F, s * 0.14F, s * 0.14F);
                break;
            }
            case VectorGlyphKind.MemoryRam:
            {
                RectangleF body = new(x + s * 0.12F, y + s * 0.28F, s * 0.76F, s * 0.38F);
                DrawRoundedRect(g, pen, body, s * 0.07F);
                g.FillRectangle(brush, x + s * 0.22F, y + s * 0.38F, s * 0.14F, s * 0.18F);
                g.FillRectangle(brush, x + s * 0.43F, y + s * 0.38F, s * 0.14F, s * 0.18F);
                g.FillRectangle(brush, x + s * 0.64F, y + s * 0.38F, s * 0.14F, s * 0.18F);
                float[] pins = { 0.24F, 0.38F, 0.50F, 0.62F, 0.76F };
                foreach (float p in pins)
                {
                    g.DrawLine(pen, x + s * p, y + s * 0.66F, x + s * p, y + s * 0.78F);
                }
                break;
            }
            case VectorGlyphKind.HardDrive:
            {
                RectangleF drive = new(x + s * 0.14F, y + s * 0.22F, s * 0.72F, s * 0.56F);
                DrawRoundedRect(g, pen, drive, s * 0.10F);
                g.DrawLine(pen, x + s * 0.15F, y + s * 0.56F, x + s * 0.85F, y + s * 0.56F);
                float r = s * 0.055F;
                g.FillEllipse(brush, x + s * 0.68F - r, y + s * 0.67F - r, r * 2F, r * 2F);
                g.FillEllipse(brush, x + s * 0.52F - r, y + s * 0.67F - r, r * 2F, r * 2F);
                break;
            }
            case VectorGlyphKind.Minimize:
            {
                float cy = y + s * 0.52F;
                g.DrawLine(pen, x + s * 0.22F, cy, x + s * 0.78F, cy);
                break;
            }
            case VectorGlyphKind.Maximize:
            {
                RectangleF rect = new(x + s * 0.24F, y + s * 0.24F, s * 0.52F, s * 0.52F);
                DrawRoundedRect(g, pen, rect, s * 0.05F);
                break;
            }
            case VectorGlyphKind.Restore:
            {
                RectangleF back = new(x + s * 0.34F, y + s * 0.20F, s * 0.44F, s * 0.44F);
                RectangleF front = new(x + s * 0.22F, y + s * 0.34F, s * 0.44F, s * 0.44F);
                g.DrawLine(pen, back.Left, back.Top, back.Right, back.Top);
                g.DrawLine(pen, back.Right, back.Top, back.Right, back.Bottom);
                g.DrawRectangle(pen, front.X, front.Y, front.Width, front.Height);
                break;
            }
            case VectorGlyphKind.Close:
            {
                g.DrawLine(pen, x + s * 0.24F, y + s * 0.24F, x + s * 0.76F, y + s * 0.76F);
                g.DrawLine(pen, x + s * 0.76F, y + s * 0.24F, x + s * 0.24F, y + s * 0.76F);
                break;
            }
        }

        g.SmoothingMode = previousSmoothing;
    }

    private static void DrawRoundedRect(Graphics g, Pen pen, RectangleF rect, float radius)
    {
        using GraphicsPath path = AnimatedCardPanel.CreateRoundedPath(rect, radius);
        g.DrawPath(pen, path);
    }
}

public sealed class StatusPillBadge : Control
{
    private Color fillColor = Color.FromArgb(0x1C, 0x3A, 0x33);
    private Color textColor = ThemePalette.SemanticSuccess;
    private Color parentSurfaceColor = Color.FromArgb(0x0F, 0x14, 0x18);
    private bool showDot;

    public StatusPillBadge()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        Font = UiFonts.LabelSm;
        Padding = new Padding(10, 4, 10, 4);
        Size = new Size(88, 24);
    }

    public Color FillColor
    {
        get => fillColor;
        set
        {
            fillColor = value;
            Invalidate();
        }
    }

    public Color TextColor
    {
        get => textColor;
        set
        {
            textColor = value;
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

    public bool ShowDot
    {
        get => showDot;
        set
        {
            showDot = value;
            ResizeToContent();
            Invalidate();
        }
    }

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            string normalized = value ?? string.Empty;
            if (base.Text == normalized)
            {
                return;
            }

            base.Text = normalized;
            ResizeToContent();
            Invalidate();
        }
    }

    public void ApplyStatus(string text, Color semanticColor, Color surfaceBehindBadge, bool withDot = false)
    {
        showDot = withDot;
        textColor = semanticColor;
        fillColor = ThemePalette.Blend(semanticColor, surfaceBehindBadge, 0.16F);
        parentSurfaceColor = surfaceBehindBadge;
        base.Text = text;
        ResizeToContent();
        Invalidate();
    }

    public void ResizeToContent()
    {
        Size preferred = GetPreferredSize(Size.Empty);
        Size = preferred;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size textSize = TextRenderer.MeasureText(
            string.IsNullOrEmpty(Text) ? " " : Text,
            Font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        int dotSpace = ShowDot ? 14 : 0;
        int width = Math.Max(48, textSize.Width + Padding.Horizontal + dotSpace);
        int height = Math.Max(22, textSize.Height + Padding.Vertical);
        return new Size(width, height);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(ParentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        RectangleF pillBounds = new(0.5F, 0.5F, Math.Max(1F, Width - 2F), Math.Max(1F, Height - 2F));
        using GraphicsPath path = AnimatedCardPanel.CreateRoundedPath(pillBounds, pillBounds.Height / 2F);
        using var fillBrush = new SolidBrush(FillColor);
        e.Graphics.FillPath(fillBrush, path);

        int textLeft = Padding.Left;
        if (ShowDot)
        {
            float dotSize = 7.5F;
            float dotY = (Height - dotSize) / 2F;
            using var dotBrush = new SolidBrush(TextColor);
            e.Graphics.FillEllipse(dotBrush, Padding.Left, dotY, dotSize, dotSize);
            textLeft += 13;
        }

        Rectangle textRect = new(textLeft, 0, Math.Max(1, Width - textLeft - Padding.Right), Height);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            textRect,
            TextColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }
}

public sealed class IconBadgeBox : Control
{
    private Color fillColor = Color.FromArgb(0x25, 0x2B, 0x2E);
    private Color borderColor = Color.FromArgb(0x3E, 0x48, 0x4F);
    private Color glyphColor = Color.FromArgb(0x8E, 0xD5, 0xFF);
    private Color parentSurfaceColor = Color.FromArgb(0x0F, 0x14, 0x18);
    private VectorGlyphKind glyph = VectorGlyphKind.Monitoring;
    private int cornerRadius = 12;
    private int glyphPadding = 10;
    private bool showBorder = true;

    public IconBadgeBox()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        Size = new Size(44, 44);
    }

    public Color FillColor
    {
        get => fillColor;
        set
        {
            fillColor = value;
            Invalidate();
        }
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

    public Color GlyphColor
    {
        get => glyphColor;
        set
        {
            glyphColor = value;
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

    public VectorGlyphKind Glyph
    {
        get => glyph;
        set
        {
            glyph = value;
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

    public int GlyphPadding
    {
        get => glyphPadding;
        set
        {
            glyphPadding = Math.Max(2, value);
            Invalidate();
        }
    }

    public bool ShowBorder
    {
        get => showBorder;
        set
        {
            showBorder = value;
            Invalidate();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(ParentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        RectangleF box = new(0.5F, 0.5F, Math.Max(1F, Width - 2F), Math.Max(1F, Height - 2F));
        using GraphicsPath path = AnimatedCardPanel.CreateRoundedPath(box, CornerRadius);
        using var fillBrush = new SolidBrush(FillColor);
        e.Graphics.FillPath(fillBrush, path);

        if (ShowBorder && BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, 1F);
            e.Graphics.DrawPath(pen, path);
        }

        RectangleF iconBounds = new(
            GlyphPadding,
            GlyphPadding,
            Math.Max(4F, Width - GlyphPadding * 2F),
            Math.Max(4F, Height - GlyphPadding * 2F));
        VectorGlyphs.Draw(e.Graphics, Glyph, iconBounds, GlyphColor);
    }
}

public enum ButtonVariant
{
    Primary,
    Secondary,
    TabActive,
    TabInactive,
    Ghost,
    WindowControl,
    WindowClose
}

public sealed class ModernButton : Control
{
    private ButtonVariant variant = ButtonVariant.Secondary;
    private VectorGlyphKind? glyph;
    private int cornerRadius = 8;
    private Color normalFill;
    private Color hoverFill;
    private Color pressedFill;
    private Color borderColor;
    private Color foregroundColor;
    private Color parentSurfaceColor;
    private bool isHovered;
    private bool isPressed;

    public ModernButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable |
            ControlStyles.UserPaint,
            true);

        Font = UiFonts.LabelLg;
        Cursor = Cursors.Hand;
        Size = new Size(124, 38);
        ApplyPalette(ThemePalette.Dark, Color.FromArgb(0x0F, 0x14, 0x18));
    }

    public ButtonVariant Variant
    {
        get => variant;
        set
        {
            variant = value;
            Invalidate();
        }
    }

    public VectorGlyphKind? Glyph
    {
        get => glyph;
        set
        {
            glyph = value;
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

    public Color ParentSurfaceColor
    {
        get => parentSurfaceColor;
        set
        {
            parentSurfaceColor = value;
            Invalidate();
        }
    }

    public void ApplyPalette(ThemePalette palette, Color? parentSurface = null)
    {
        parentSurfaceColor = parentSurface ?? palette.Surface;
        switch (variant)
        {
            case ButtonVariant.Primary:
                normalFill = palette.Primary;
                hoverFill = ThemePalette.Blend(palette.OnPrimary, palette.Primary, 0.12F);
                pressedFill = ThemePalette.Blend(palette.OnPrimary, palette.Primary, 0.22F);
                borderColor = Color.Transparent;
                foregroundColor = palette.OnPrimary;
                break;

            case ButtonVariant.Secondary:
                normalFill = palette.SurfaceHigh;
                hoverFill = palette.SurfaceHighest;
                pressedFill = ThemePalette.Blend(palette.OnSurface, palette.SurfaceHighest, 0.10F);
                borderColor = palette.OutlineVariant;
                foregroundColor = palette.OnSurface;
                break;

            case ButtonVariant.TabActive:
                normalFill = palette.Primary;
                hoverFill = palette.Primary;
                pressedFill = ThemePalette.Blend(palette.OnPrimary, palette.Primary, 0.12F);
                borderColor = Color.Transparent;
                foregroundColor = palette.OnPrimary;
                break;

            case ButtonVariant.TabInactive:
                normalFill = palette.SurfaceLow;
                hoverFill = palette.SurfaceContainer;
                pressedFill = palette.SurfaceHigh;
                borderColor = Color.Transparent;
                foregroundColor = palette.OnSurfaceVariant;
                break;

            case ButtonVariant.Ghost:
                normalFill = parentSurfaceColor;
                hoverFill = palette.SurfaceHigh;
                pressedFill = palette.SurfaceHighest;
                borderColor = palette.OutlineVariant;
                foregroundColor = palette.OnSurfaceVariant;
                break;

            case ButtonVariant.WindowControl:
                normalFill = parentSurfaceColor;
                hoverFill = palette.SurfaceHigh;
                pressedFill = palette.SurfaceHighest;
                borderColor = Color.Transparent;
                foregroundColor = palette.OnSurfaceVariant;
                break;

            case ButtonVariant.WindowClose:
                normalFill = parentSurfaceColor;
                hoverFill = ThemePalette.SemanticCritical;
                pressedFill = ThemePalette.Blend(Color.Black, ThemePalette.SemanticCritical, 0.15F);
                borderColor = Color.Transparent;
                foregroundColor = palette.OnSurfaceVariant;
                break;
        }

        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int iconWidth = Glyph.HasValue ? 24 : 0;
        if (string.IsNullOrEmpty(Text))
        {
            return new Size(34, 28);
        }

        Size textSize = TextRenderer.MeasureText(
            Text,
            Font,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        int width = textSize.Width + iconWidth + 28;
        return new Size(Math.Max(84, width), 38);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        isHovered = false;
        isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            isPressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
        {
            isPressed = false;
            Invalidate();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            e.Handled = true;
            OnClick(EventArgs.Empty);
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(ParentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color activeFill = isPressed
            ? pressedFill
            : isHovered
                ? hoverFill
                : normalFill;
        Color activeForeground = variant == ButtonVariant.WindowClose && (isHovered || isPressed)
            ? Color.White
            : foregroundColor;

        RectangleF box = new(0.5F, 0.5F, Math.Max(1F, Width - 2F), Math.Max(1F, Height - 2F));
        using GraphicsPath path = AnimatedCardPanel.CreateRoundedPath(box, CornerRadius);
        using var fillBrush = new SolidBrush(activeFill);
        e.Graphics.FillPath(fillBrush, path);

        if (borderColor != Color.Transparent)
        {
            using var borderPen = new Pen(borderColor, 1F);
            e.Graphics.DrawPath(borderPen, path);
        }

        if (Focused && TabStop)
        {
            RectangleF focusBox = RectangleF.Inflate(box, -1.5F, -1.5F);
            using GraphicsPath focusPath = AnimatedCardPanel.CreateRoundedPath(focusBox, Math.Max(2, CornerRadius - 1));
            using var focusPen = new Pen(Color.FromArgb(140, activeForeground), 1.2F);
            e.Graphics.DrawPath(focusPen, focusPath);
        }

        if (string.IsNullOrEmpty(Text) && Glyph.HasValue)
        {
            float iconSize = Math.Min(16F, Math.Min(Width, Height) - 10F);
            RectangleF iconRect = new(
                (Width - iconSize) / 2F,
                (Height - iconSize) / 2F,
                iconSize,
                iconSize);
            VectorGlyphs.Draw(e.Graphics, Glyph.Value, iconRect, activeForeground);
            return;
        }

        if (Glyph.HasValue)
        {
            const float iconSize = 18F;
            const float gap = 7F;
            Size textSize = TextRenderer.MeasureText(
                Text,
                Font,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            float totalWidth = iconSize + gap + textSize.Width;
            float startX = Math.Max(8F, (Width - totalWidth) / 2F);
            RectangleF iconRect = new(startX, (Height - iconSize) / 2F, iconSize, iconSize);
            VectorGlyphs.Draw(e.Graphics, Glyph.Value, iconRect, activeForeground);

            Rectangle textRect = new(
                (int)Math.Round(startX + iconSize + gap),
                0,
                Math.Max(1, Width - (int)Math.Round(startX + iconSize + gap) - 6),
                Height);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                textRect,
                activeForeground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
        else
        {
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                activeForeground,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }
}

public sealed class RoundedProgressBar : Control
{
    private float value;
    private Color trackColor = Color.FromArgb(0x30, 0x35, 0x39);
    private Color fillColor = Color.FromArgb(0x8E, 0xD5, 0xFF);
    private Color parentSurfaceColor = Color.FromArgb(0x17, 0x1C, 0x20);

    public RoundedProgressBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        Height = 10;
    }

    public float Value
    {
        get => value;
        set
        {
            float clamped = float.IsFinite(value) ? Math.Clamp(value, 0F, 100F) : 0F;
            if (Math.Abs(this.value - clamped) < 0.01F)
            {
                return;
            }

            this.value = clamped;
            Invalidate();
        }
    }

    public Color TrackColor
    {
        get => trackColor;
        set
        {
            trackColor = value;
            Invalidate();
        }
    }

    public Color FillColor
    {
        get => fillColor;
        set
        {
            fillColor = value;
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

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(ParentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        float h = Math.Max(2F, Height - 1F);
        float radius = h / 2F;
        RectangleF trackBounds = new(0F, 0F, Math.Max(1F, Width - 1F), h);
        using GraphicsPath trackPath = AnimatedCardPanel.CreateRoundedPath(trackBounds, radius);
        using var trackBrush = new SolidBrush(TrackColor);
        e.Graphics.FillPath(trackBrush, trackPath);

        if (value > 0.2F)
        {
            float fillWidth = Math.Max(h, trackBounds.Width * (value / 100F));
            fillWidth = Math.Min(trackBounds.Width, fillWidth);
            RectangleF fillBounds = new(0F, 0F, fillWidth, h);
            using GraphicsPath fillPath = AnimatedCardPanel.CreateRoundedPath(fillBounds, radius);
            using var fillBrush = new SolidBrush(FillColor);
            e.Graphics.FillPath(fillBrush, fillPath);
        }
    }
}

public sealed class ModernToggleSwitch : Control
{
    private bool isChecked;
    private Color offTrackColor = Color.FromArgb(0x30, 0x35, 0x39);
    private Color onTrackColor = Color.FromArgb(0x8E, 0xD5, 0xFF);
    private Color offThumbColor = Color.FromArgb(0xBD, 0xC8, 0xD1);
    private Color onThumbColor = Color.FromArgb(0x00, 0x35, 0x4A);
    private Color parentSurfaceColor = Color.FromArgb(0x1B, 0x20, 0x24);

    public ModernToggleSwitch()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable |
            ControlStyles.UserPaint,
            true);

        Cursor = Cursors.Hand;
        Size = new Size(44, 24);
    }

    public event EventHandler? CheckedChanged;

    public bool Checked
    {
        get => isChecked;
        set
        {
            if (isChecked == value)
            {
                return;
            }

            isChecked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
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

    public void ApplyPalette(ThemePalette palette, Color? parentSurface = null)
    {
        parentSurfaceColor = parentSurface ?? palette.SurfaceContainer;
        offTrackColor = palette.SurfaceHighest;
        onTrackColor = palette.Primary;
        offThumbColor = palette.OnSurfaceVariant;
        onThumbColor = palette.OnPrimary;
        Invalidate();
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Focus();
        Checked = !Checked;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            e.Handled = true;
            Checked = !Checked;
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(ParentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        RectangleF track = new(0.5F, 0.5F, Math.Max(1F, Width - 2F), Math.Max(1F, Height - 2F));
        using GraphicsPath trackPath = AnimatedCardPanel.CreateRoundedPath(track, track.Height / 2F);
        using var trackBrush = new SolidBrush(isChecked ? onTrackColor : offTrackColor);
        e.Graphics.FillPath(trackBrush, trackPath);

        if (Focused)
        {
            using var focusPen = new Pen(isChecked ? onTrackColor : offThumbColor, 1.5F);
            e.Graphics.DrawPath(focusPen, trackPath);
        }

        float thumbSize = Math.Max(10F, Height - 6F);
        float thumbX = isChecked ? Width - thumbSize - 3.5F : 3.5F;
        float thumbY = (Height - thumbSize) / 2F;
        using var thumbBrush = new SolidBrush(isChecked ? onThumbColor : offThumbColor);
        e.Graphics.FillEllipse(thumbBrush, thumbX, thumbY, thumbSize, thumbSize);
    }
}

public sealed class RoundedInputBox : Panel
{
    private readonly NumericUpDown innerNumeric;
    private Color fillColor = Color.FromArgb(0x1B, 0x20, 0x24);
    private Color borderColor = Color.FromArgb(0x3E, 0x48, 0x4F);
    private Color focusBorderColor = Color.FromArgb(0x8E, 0xD5, 0xFF);
    private Color parentSurfaceColor = Color.FromArgb(0x17, 0x1C, 0x20);
    private bool innerFocused;

    public RoundedInputBox(NumericUpDown numeric)
    {
        innerNumeric = numeric;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        Padding = new Padding(10, 6, 10, 6);
        Height = 36;

        innerNumeric.BorderStyle = BorderStyle.None;
        innerNumeric.Font = UiFonts.MonoSm;
        innerNumeric.Dock = DockStyle.None;
        innerNumeric.Anchor = AnchorStyles.None;
        innerNumeric.TextAlign = HorizontalAlignment.Left;
        innerNumeric.GotFocus += (_, _) =>
        {
            innerFocused = true;
            Invalidate();
        };
        innerNumeric.LostFocus += (_, _) =>
        {
            innerFocused = false;
            Invalidate();
        };

        Controls.Add(innerNumeric);
    }

    public void ApplyPalette(ThemePalette palette, Color? parentSurface = null)
    {
        parentSurfaceColor = parentSurface ?? palette.SurfaceLow;
        fillColor = palette.SurfaceContainer;
        borderColor = palette.OutlineVariant;
        focusBorderColor = palette.Primary;
        BackColor = fillColor;
        innerNumeric.BackColor = fillColor;
        innerNumeric.ForeColor = palette.OnSurface;
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (innerNumeric is not null)
        {
            int y = Math.Max(4, (Height - innerNumeric.Height) / 2);
            Rectangle targetBounds = new(10, y, Math.Max(20, Width - 20), innerNumeric.Height);
            if (innerNumeric.Bounds != targetBounds)
            {
                innerNumeric.Bounds = targetBounds;
            }
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(parentSurfaceColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF box = new(0.5F, 0.5F, Math.Max(1F, Width - 2F), Math.Max(1F, Height - 2F));
        using GraphicsPath path = AnimatedCardPanel.CreateRoundedPath(box, 8F);
        using var fillBrush = new SolidBrush(fillColor);
        e.Graphics.FillPath(fillBrush, path);

        using var borderPen = new Pen(innerFocused ? focusBorderColor : borderColor, innerFocused ? 1.5F : 1F);
        e.Graphics.DrawPath(borderPen, path);
    }
}

public sealed class DoubleBufferedPanel : Panel
{
    public DoubleBufferedPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }
}
