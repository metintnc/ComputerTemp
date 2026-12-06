namespace Temp;

public sealed class WidgetController
{
    private readonly Form form;
    private readonly NotifyIcon trayIcon;
    private readonly ToolStripMenuItem showHideMenuItem;
    private readonly ToolStripMenuItem widgetModeMenuItem;
    private readonly Action<bool> setWidgetModeLayout;
    private Rectangle normalBounds;
    private FormBorderStyle normalBorderStyle;
    private bool normalTopMost;
    private double normalOpacity;
    private FormWindowState normalWindowState;
    private Size normalMinimumSize;
    private bool widgetMode;
    private Point dragStart;
    private bool dragging;

    public WidgetController(
        Form form,
        NotifyIcon trayIcon,
        ToolStripMenuItem showHideMenuItem,
        ToolStripMenuItem widgetModeMenuItem,
        Action<bool> setWidgetModeLayout)
    {
        this.form = form;
        this.trayIcon = trayIcon;
        this.showHideMenuItem = showHideMenuItem;
        this.widgetModeMenuItem = widgetModeMenuItem;
        this.setWidgetModeLayout = setWidgetModeLayout;
    }

    public bool IsWidgetMode => widgetMode;

    public void AddDragHandlers(Control root)
    {
        root.MouseDown += Drag_MouseDown;
        root.MouseMove += Drag_MouseMove;
        root.MouseUp += Drag_MouseUp;

        foreach (Control child in root.Controls)
        {
            AddDragHandlers(child);
        }
    }

    public void SetWidgetMode(bool enabled)
    {
        if (enabled == widgetMode)
        {
            return;
        }

        if (enabled)
        {
            normalBounds = form.Bounds;
            normalBorderStyle = form.FormBorderStyle;
            normalTopMost = form.TopMost;
            normalOpacity = form.Opacity;
            normalWindowState = form.WindowState;
            normalMinimumSize = form.MinimumSize;

            widgetMode = true;
            form.WindowState = FormWindowState.Normal;
            form.MinimumSize = new Size(340, 180);
            form.FormBorderStyle = FormBorderStyle.None;
            form.TopMost = true;
            form.Opacity = 0.90;
            setWidgetModeLayout(true);
            form.Size = new Size(380, 190);

            Rectangle workArea = Screen.FromControl(form).WorkingArea;
            form.Location = new Point(
                workArea.Right - form.Width - 20,
                workArea.Bottom - form.Height - 20);

            widgetModeMenuItem.Text = "Normal moda dön";
        }
        else
        {
            widgetMode = false;
            setWidgetModeLayout(false);

            form.MinimumSize = normalMinimumSize;
            form.FormBorderStyle = normalBorderStyle;
            form.TopMost = normalTopMost;
            form.Opacity = normalOpacity;
            form.Bounds = normalBounds;
            form.WindowState = normalWindowState;
            widgetModeMenuItem.Text = "Floating Widget modu";
        }
    }

    public void HideToTray()
    {
        form.Hide();
        trayIcon.Visible = true;
        showHideMenuItem.Text = "Göster";
    }

    public void ToggleWindowVisibility()
    {
        if (form.Visible)
        {
            HideToTray();
            return;
        }

        form.Show();
        form.WindowState = FormWindowState.Normal;
        form.Activate();
        trayIcon.Visible = false;
        showHideMenuItem.Text = "Gizle";
    }

    private void Drag_MouseDown(object? sender, MouseEventArgs e)
    {
        if (!widgetMode || e.Button != MouseButtons.Left)
        {
            return;
        }

        dragging = true;
        dragStart = Cursor.Position;
    }

    private void Drag_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!widgetMode || !dragging)
        {
            return;
        }

        Point currentPosition = Cursor.Position;
        form.Location = new Point(
            form.Left + currentPosition.X - dragStart.X,
            form.Top + currentPosition.Y - dragStart.Y);
        dragStart = currentPosition;
    }

    private void Drag_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            dragging = false;
        }
    }
}
