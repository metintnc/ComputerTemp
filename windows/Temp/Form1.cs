using System.Management;
using System.Globalization;
using System.Media;
using System.Windows.Forms.DataVisualization.Charting;
using Microsoft.Win32;

namespace Temp
{
    public partial class Form1 : Form
    {
        private readonly HardwareMonitor hardwareMonitor;
        private readonly Logger logger;
        private readonly AppSettings appSettings;
        private readonly SafetyMonitor safetyMonitor;
        private readonly AlertService alertService;
        private readonly MovingAverage cpuTemperatureAverage = new(5);
        private readonly MonitoringCoordinator monitoringCoordinator;
        private bool resourcesDisposed;
        private DateTime? lastLogUtc;
        private Label gpuCardValue = null!;
        private Label memoryCardValue = null!;
        private Label diskCardValue = null!;
        private readonly Dictionary<string, Label[]> coreValueLabels = new(StringComparer.OrdinalIgnoreCase);
        private FlowLayoutPanel coreFlowPanel = null!;
        private Label cpuCardValue = null!;
        private Label cpuCardTitle = null!;
        private Label gpuCardTitle = null!;
        private ProgressBar gpuTemperatureProgressBar = null!;
        private FlowLayoutPanel metricCardsPanel = null!;
        private AnimatedCardPanel cpuCardPanel = null!;
        private AnimatedCardPanel gpuCardPanel = null!;
        private readonly System.Windows.Forms.Timer pulseTimer = new()
        {
            Interval = 180
        };
        private bool cpuTemperatureCritical;
        private bool gpuTemperatureCritical;
        private bool pulseVisible;
        private CircularProgressGauge cpuTemperatureGauge = null!;
        private CircularProgressGauge cpuUsageGauge = null!;
        private CircularProgressGauge gpuTemperatureGauge = null!;
        private CircularProgressGauge gpuUsageGauge = null!;
        private Button minimizeButton = null!;
        private Button maximizeButton = null!;
        private Button closeButton = null!;
        private Chart historyChart = null!;
        private readonly List<Chart> historyCharts = new();
        private ChartHistoryController chartHistoryController = null!;
        private TabControl contentTabs = null!;
        private TabPage homeTabPage = null!;
        private TabPage chartsTabPage = null!;
        private FlowLayoutPanel chartsPanel = null!;
        private static readonly TimeSpan AlertCooldown = TimeSpan.FromMinutes(5);
        private DateTime? lastTemperatureAlertUtc;
        private WidgetController widgetController = null!;
        private Point titleDragStart;
        private bool titleDragging;
        private ContextMenuStrip historyChartMenu = null!;
        private const int WmNcHitTest = 0x84;
        private const int HtLeft = 10;
        private const int HtRight = 11;
        private const int HtTop = 12;
        private const int HtTopLeft = 13;
        private const int HtTopRight = 14;
        private const int HtBottom = 15;
        private const int HtBottomLeft = 16;
        private const int HtBottomRight = 17;
        private const int ResizeBorder = 8;

        public Form1()
        {
            InitializeComponent();
            FormBorderStyle = FormBorderStyle.None;
            CreateContentTabs();
            CreateCustomTitleBar();
            appSettings = AppSettings.Load(out string? settingsError);
            hardwareMonitor = new HardwareMonitor();
            monitoringCoordinator = new MonitoringCoordinator(
                hardwareMonitor.ReadMetrics,
                metrics => InvokeOnUi(() => ApplyMetricsToUi(metrics)),
                error => HandleMonitoringError(error));
            logger = new Logger();
            alertService = new AlertService(
                trayIcon,
                AlertCooldown);
            safetyMonitor = new SafetyMonitor(
                (float)Math.Clamp(
                    appSettings.SafetyTemperatureCelsius,
                    85M,
                    115M),
                TimeSpan.FromSeconds(Math.Clamp(
                    appSettings.SafetyDurationSeconds,
                    5,
                    3600)),
                appSettings.SafetyAction,
                appSettings.SafetyExecutablePath,
                appSettings.SafetyTestMode);
            intervalNumericUpDown.Value = Math.Clamp(
                appSettings.RefreshIntervalSeconds,
                intervalNumericUpDown.Minimum,
                intervalNumericUpDown.Maximum);
            criticalTemperatureNumericUpDown.Value =
                Math.Clamp(
                    appSettings.CriticalTemperatureCelsius,
                    criticalTemperatureNumericUpDown.Minimum,
                    criticalTemperatureNumericUpDown.Maximum);
            useTemperatureColorsCheckBox.Checked =
                appSettings.UseTemperatureColors;
            startWithWindowsCheckBox.Checked =
                appSettings.StartWithWindows;
            darkThemeCheckBox.Checked =
                appSettings.Theme == ThemeMode.Dark;
            if (settingsError is not null)
            {
                statusLabel.Text = settingsError;
            }

            processorNameLabel.Text = $"İşlemci: {GetProcessorName()}";
            CreateMetricCards();
            CreateCircularGauges();
            CreateHistoryChart();
            LayoutResponsiveControls();
            chartHistoryController = new ChartHistoryController(historyCharts);
            widgetController = new WidgetController(
                this,
                controlsPanel,
                coreFlowPanel,
                chartsPanel,
                trayIcon,
                showHideMenuItem,
                widgetModeMenuItem,
                SetMetricCardsVisible);
            pulseTimer.Tick += pulseTimer_Tick;
            pulseTimer.Start();
            ApplySelectedTheme();
            widgetController.AddDragHandlers(this);
            AddButtonHoverEffects(this);
            Load += Form1_Load;
            FormClosing += form1_FormClosing;
        }

        private void pulseTimer_Tick(object? sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            pulseVisible = !pulseVisible;
            cpuCardPanel.SetPulse(cpuTemperatureCritical, pulseVisible);
            gpuCardPanel.SetPulse(gpuTemperatureCritical, pulseVisible);
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            ConfigureHistoryCharts();
            ApplySelectedTheme();
        }

        private void toggleButton_Click(object? sender, EventArgs e)
        {
            if (monitoringCoordinator.IsRunning)
            {
                monitoringCoordinator.Stop();
                toggleButton.Text = "Başlat";
                statusLabel.Text = "Ölçüm durduruldu.";
                return;
            }

            monitoringCoordinator.Start();
            toggleButton.Text = "Durdur";
            statusLabel.Text = "CPU sıcaklığı okunuyor...";
        }

        private void intervalNumericUpDown_ValueChanged(object? sender, EventArgs e)
        {
            if (!monitoringCoordinator.SetInterval(intervalNumericUpDown.Value))
            {
                intervalNumericUpDown.Value = 1.0M;
                statusLabel.Text = "Yenileme sıklığı 0,1–60 saniye arasında olmalıdır.";
            }
        }

        private void HandleMonitoringError(Exception exception)
        {
            AppLogger.Error("Donanım okuması başarısız.", exception);
            InvokeOnUi(() =>
            {
                temperatureLabel.Text = "-- °C";
                temperatureProgressBar.Value = 0;
                cpuTemperatureGauge.Value = null;
                cpuUsageGauge.Value = null;
                gpuTemperatureGauge.Value = null;
                gpuUsageGauge.Value = null;
                cpuTemperatureCritical = false;
                gpuTemperatureCritical = false;
                cpuCardPanel.SetPulse(false, false);
                gpuCardPanel.SetPulse(false, false);
                ResetTemperatureColors();
                statusLabel.Text = $"Sıcaklık okunamadı: {exception.Message}";
            });
        }

        private void ApplyMetricsToUi(HardwareMetrics metrics)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            statusLabel.Text = $"Son güncelleme: {DateTime.Now:T}";

            if (metrics.CpuTemperature is float rawTemperature)
            {
                float smoothedTemperature =
                    cpuTemperatureAverage.Add(rawTemperature);
                metrics = metrics with
                {
                    CpuTemperature = smoothedTemperature
                };
            }
            else
            {
                cpuTemperatureAverage.Clear();
            }

            UpdateMetricCards(metrics);
            UpdateCoreCards(metrics.Cores);
            chartHistoryController.Update(metrics);
            LogMetricsIfDue(metrics);

            if (metrics.CpuTemperature is float value)
            {
                temperatureLabel.Text =
                    $"{value.ToString("F1", CultureInfo.GetCultureInfo("tr-TR"))} °C";
                temperatureProgressBar.Value = Math.Clamp(
                    (int)Math.Round(value),
                    0,
                    temperatureProgressBar.Maximum);
                UpdateTemperatureColors(value);
                CheckCriticalTemperature(value);

                if (appSettings.SafetyEnabled)
                {
                    try
                    {
                        safetyMonitor.Observe(value, ShowSafetyAlert);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.Error("Güvenlik eylemi gerçekleştirilemedi.", ex);
                        statusLabel.Text =
                            $"Güvenlik eylemi gerçekleştirilemedi: {ex.Message}";
                    }
                }
            }
            else
            {
                temperatureLabel.Text = "-- °C";
                temperatureProgressBar.Value = 0;
                cpuTemperatureGauge.Value = null;
                cpuUsageGauge.Value = null;
                gpuTemperatureGauge.Value = null;
                gpuUsageGauge.Value = null;
                cpuTemperatureCritical = false;
                gpuTemperatureCritical = false;
                cpuCardPanel.SetPulse(false, false);
                gpuCardPanel.SetPulse(false, false);
                ResetTemperatureColors();
                lastTemperatureAlertUtc = null;
                statusLabel.Text =
                    "Bu bilgisayarda CPU sıcaklık sensörü bulunamadı.";
            }
        }

        private void InvokeOnUi(Action action)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);
                }
                catch (System.ComponentModel.InvalidAsynchronousStateException)
                {
                }
                catch (ObjectDisposedException)
                {
                }

                return;
            }

            action();
        }

        private void CheckCriticalTemperature(float temperature)
        {
            float threshold = (float)criticalTemperatureNumericUpDown.Value;

            if (temperature < threshold)
            {
                lastTemperatureAlertUtc = null;
                alertService.Reset();
                return;
            }

            DateTime now = DateTime.UtcNow;
            if (lastTemperatureAlertUtc.HasValue &&
                now - lastTemperatureAlertUtc.Value < AlertCooldown)
            {
                return;
            }

            if (alertService.Show(
                    "CPU sıcaklık uyarısı",
                    $"CPU sıcaklığı {temperature.ToString("F1", CultureInfo.GetCultureInfo("tr-TR"))} °C. " +
                    $"Kritik eşik: {threshold.ToString("F1", CultureInfo.GetCultureInfo("tr-TR"))} °C.",
                    ToolTipIcon.Warning,
                    5000))
            {
                lastTemperatureAlertUtc = now;
            }
        }

        private void ShowSafetyAlert(string message)
        {
            alertService.Show(
                "Donanım güvenliği uyarısı",
                message,
                ToolTipIcon.Error,
                10000,
                force: true);
            statusLabel.Text = message;
        }

        private void form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (resourcesDisposed)
            {
                return;
            }

            monitoringCoordinator.Dispose();
            pulseTimer.Stop();
            pulseTimer.Dispose();
            trayIcon.Visible = false;
            trayIcon.Dispose();
            hardwareMonitor.Dispose();
            logger.Dispose();
            SaveApplicationSettings();
            resourcesDisposed = true;
        }

        private void SaveApplicationSettings()
        {
            appSettings.RefreshIntervalSeconds =
                intervalNumericUpDown.Value;
            appSettings.CriticalTemperatureCelsius =
                criticalTemperatureNumericUpDown.Value;
            appSettings.UseTemperatureColors =
                useTemperatureColorsCheckBox.Checked;
            appSettings.StartWithWindows =
                startWithWindowsCheckBox.Checked;
            appSettings.Theme = darkThemeCheckBox.Checked
                ? ThemeMode.Dark
                : ThemeMode.Light;

            try
            {
                appSettings.Save();
            }
            catch (IOException ex)
            {
                statusLabel.Text = $"Ayarlar kaydedilemedi: {ex.Message}";
            }
        }

        private void startWithWindowsCheckBox_CheckedChanged(
            object? sender,
            EventArgs e)
        {
            try
            {
                using RegistryKey? runKey = Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run");

                if (runKey is null)
                {
                    throw new InvalidOperationException(
                        "Windows başlangıç kayıt anahtarı açılamadı.");
                }

                if (startWithWindowsCheckBox.Checked)
                {
                    string executablePath = Environment.ProcessPath
                        ?? Application.ExecutablePath;
                    runKey.SetValue(
                        "CpuMonitor",
                        $"\"{executablePath}\"");
                }
                else
                {
                    runKey.DeleteValue("CpuMonitor", throwOnMissingValue: false);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                AppLogger.Error("Windows başlangıç ayarı değiştirilemedi.", ex);
                startWithWindowsCheckBox.CheckedChanged -=
                    startWithWindowsCheckBox_CheckedChanged;
                startWithWindowsCheckBox.Checked = !startWithWindowsCheckBox.Checked;
                startWithWindowsCheckBox.CheckedChanged +=
                    startWithWindowsCheckBox_CheckedChanged;
                MessageBox.Show(
                    this,
                    $"Windows başlangıç ayarı değiştirilemedi:\n{ex.Message}",
                    "Ayar hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void useTemperatureColorsCheckBox_CheckedChanged(
            object? sender,
            EventArgs e)
        {
            if (!useTemperatureColorsCheckBox.Checked)
            {
                ResetTemperatureColors();
            }
        }

        private void darkThemeCheckBox_CheckedChanged(
            object? sender,
            EventArgs e)
        {
            ApplySelectedTheme();
        }

        private void ApplySelectedTheme()
        {
            ThemeManager.Apply(
                this,
                darkThemeCheckBox.Checked
                    ? ThemeMode.Dark
                    : ThemeMode.Light);
            UpdateCoreCardColors();
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmNcHitTest &&
                WindowState != FormWindowState.Maximized &&
                (widgetController is null || !widgetController.IsWidgetMode))
            {
                Point point = PointToClient(System.Windows.Forms.Cursor.Position);
                bool left = point.X <= ResizeBorder;
                bool right = point.X >= ClientSize.Width - ResizeBorder;
                bool top = point.Y <= ResizeBorder;
                bool bottom = point.Y >= ClientSize.Height - ResizeBorder;

                if (left && top)
                {
                    message.Result = (IntPtr)HtTopLeft;
                    return;
                }

                if (right && top)
                {
                    message.Result = (IntPtr)HtTopRight;
                    return;
                }

                if (left && bottom)
                {
                    message.Result = (IntPtr)HtBottomLeft;
                    return;
                }

                if (right && bottom)
                {
                    message.Result = (IntPtr)HtBottomRight;
                    return;
                }

                if (left)
                {
                    message.Result = (IntPtr)HtLeft;
                    return;
                }

                if (right)
                {
                    message.Result = (IntPtr)HtRight;
                    return;
                }

                if (top)
                {
                    message.Result = (IntPtr)HtTop;
                    return;
                }

                if (bottom)
                {
                    message.Result = (IntPtr)HtBottom;
                    return;
                }
            }

            base.WndProc(ref message);
        }

        private void CreateCustomTitleBar()
        {
            minimizeButton = CreateTitleBarButton("—", "Pencereyi küçült");
            maximizeButton = CreateTitleBarButton("□", "Pencereyi büyüt");
            closeButton = CreateTitleBarButton("×", "Uygulamayı kapat");

            minimizeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            maximizeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            PositionTitleBarButtons();
            headerPanel.Controls.Add(minimizeButton);
            headerPanel.Controls.Add(maximizeButton);
            headerPanel.Controls.Add(closeButton);

            minimizeButton.Click += (_, _) =>
                WindowState = FormWindowState.Minimized;
            maximizeButton.Click += (_, _) => ToggleMaximizedState();
            closeButton.Click += (_, _) => Close();
            headerPanel.Resize += (_, _) => PositionTitleBarButtons();

            headerPanel.MouseDown += titleBar_MouseDown;
            headerPanel.MouseMove += titleBar_MouseMove;
            headerPanel.MouseUp += titleBar_MouseUp;
            headerPanel.DoubleClick += (_, _) => ToggleMaximizedState();
            titleLabel.MouseDown += titleBar_MouseDown;
            titleLabel.MouseMove += titleBar_MouseMove;
            titleLabel.MouseUp += titleBar_MouseUp;
            titleLabel.DoubleClick += (_, _) => ToggleMaximizedState();
            processorNameLabel.MouseDown += titleBar_MouseDown;
            processorNameLabel.MouseMove += titleBar_MouseMove;
            processorNameLabel.MouseUp += titleBar_MouseUp;
            processorNameLabel.DoubleClick += (_, _) => ToggleMaximizedState();
        }

        private void PositionTitleBarButtons()
        {
            closeButton.Location = new Point(
                headerPanel.ClientSize.Width - closeButton.Width - 8,
                8);
            maximizeButton.Location = new Point(
                closeButton.Left - maximizeButton.Width,
                8);
            minimizeButton.Location = new Point(
                maximizeButton.Left - minimizeButton.Width,
                8);
        }

        private void ToggleMaximizedState()
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                maximizeButton.Text = "□";
                maximizeButton.AccessibleName = "Pencereyi büyüt";
                return;
            }

            WindowState = FormWindowState.Maximized;
            maximizeButton.Text = "❐";
            maximizeButton.AccessibleName = "Pencereyi geri yükle";
        }

        private static Button CreateTitleBarButton(string text, string tooltip)
        {
            var button = new Button
            {
                AccessibleName = tooltip,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 13F),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Size = new Size(40, 32),
                Text = text,
                TabStop = false,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(71, 85, 105);
            return button;
        }

        private void titleBar_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            titleDragging = true;
            titleDragStart = System.Windows.Forms.Cursor.Position;
        }

        private void titleBar_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!titleDragging)
            {
                return;
            }

            Point currentPosition = System.Windows.Forms.Cursor.Position;
            Location = new Point(
                Left + currentPosition.X - titleDragStart.X,
                Top + currentPosition.Y - titleDragStart.Y);
            titleDragStart = currentPosition;
        }

        private void titleBar_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                titleDragging = false;
            }
        }

        private void AddButtonHoverEffects(Control control)
        {
            foreach (Control child in control.Controls)
            {
                if (child is Button button &&
                    !ReferenceEquals(button, minimizeButton) &&
                    !ReferenceEquals(button, maximizeButton) &&
                    !ReferenceEquals(button, closeButton))
                {
                    button.MouseEnter += button_MouseEnter;
                    button.MouseLeave += button_MouseLeave;
                }

                AddButtonHoverEffects(child);
            }
        }

        private void button_MouseEnter(object? sender, EventArgs e)
        {
            if (sender is Button button)
            {
                button.BackColor = darkThemeCheckBox.Checked
                    ? Color.FromArgb(58, 58, 82)
                    : Color.FromArgb(235, 240, 248);
                button.FlatAppearance.BorderColor =
                    Color.FromArgb(96, 165, 250);
            }
        }

        private void button_MouseLeave(object? sender, EventArgs e)
        {
            if (sender is Button button)
            {
                button.BackColor = darkThemeCheckBox.Checked
                    ? Color.FromArgb(42, 42, 61)
                    : Color.White;
                button.FlatAppearance.BorderColor =
                    darkThemeCheckBox.Checked
                        ? Color.FromArgb(78, 78, 103)
                        : Color.FromArgb(203, 213, 225);
            }
        }

        private void LogMetricsIfDue(HardwareMetrics metrics)
        {
            if (!loggingCheckBox.Checked)
            {
                lastLogUtc = null;
                return;
            }

            TimeSpan interval = TimeSpan.FromSeconds(
                (double)logIntervalNumericUpDown.Value);
            DateTime now = DateTime.UtcNow;

            if (lastLogUtc.HasValue &&
                now - lastLogUtc.Value < interval)
            {
                return;
            }

            logger.LogMetrics(metrics);
            lastLogUtc = now;
        }

        private void exportLogButton_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                AddExtension = true,
                DefaultExt = "json",
                FileName = $"cpu-log-{DateTime.Now:yyyyMMdd-HHmmss}.json",
                Filter = "JSON dosyası (*.json)|*.json|Tüm dosyalar (*.*)|*.*",
                Title = "Logları dışa aktar"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                logger.ExportJson(dialog.FileName);
                statusLabel.Text = "Loglar JSON olarak dışa aktarıldı.";
            }
            catch (IOException ex)
            {
                AppLogger.Error("Log dışa aktarılamadı.", ex);
                MessageBox.Show(
                    this,
                    $"Log dışa aktarılamadı:\n{ex.Message}",
                    "Dışa aktarma hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void form1_Resize(object? sender, EventArgs e)
        {
            UpdateMaximizeButton();
            LayoutResponsiveControls();

            if (WindowState != FormWindowState.Minimized)
            {
                return;
            }

            widgetController.HideToTray();
        }

        private void UpdateMaximizeButton()
        {
            if (maximizeButton is null || maximizeButton.IsDisposed)
            {
                return;
            }

            bool isMaximized = WindowState == FormWindowState.Maximized;
            maximizeButton.Text = isMaximized ? "❐" : "□";
            maximizeButton.AccessibleName =
                isMaximized
                    ? "Pencereyi geri yükle"
                    : "Pencereyi büyüt";
        }

        private void trayIcon_DoubleClick(object? sender, EventArgs e)
        {
            widgetController.ToggleWindowVisibility();
        }

        private void showHideMenuItem_Click(object? sender, EventArgs e)
        {
            widgetController.ToggleWindowVisibility();
        }

        private void widgetModeMenuItem_Click(object? sender, EventArgs e)
        {
            widgetController.SetWidgetMode(!widgetController.IsWidgetMode);
        }

        private void SetMetricCardsVisible(bool visible)
        {
            if (metricCardsPanel is not null)
            {
                metricCardsPanel.Visible = visible;
            }
        }

        private void CreateContentTabs()
        {
            homeTabPage = new TabPage("Ana Sayfa")
            {
                AutoScroll = true,
                Padding = new Padding(0)
            };
            chartsTabPage = new TabPage("Grafikler")
            {
                Padding = new Padding(12)
            };
            contentTabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Name = "contentTabs"
            };
            contentTabs.TabPages.Add(homeTabPage);
            contentTabs.TabPages.Add(chartsTabPage);

            homeTabPage.Controls.AddRange(new Control[]
            {
                temperatureCaptionLabel,
                temperatureLabel,
                temperatureProgressBar,
                progressCaptionLabel
            });

            chartsPanel = new FlowLayoutPanel
            {
                AutoScroll = true,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(4),
                WrapContents = false
            };
            chartsTabPage.Controls.Add(chartsPanel);
            Controls.Add(contentTabs);
            contentTabs.BringToFront();
        }

        private void exitMenuItem_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private void CreateMetricCards()
        {
            metricCardsPanel = new FlowLayoutPanel
            {
                Location = new Point(30, 330),
                Size = new Size(740, 105),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            (AnimatedCardPanel card, Label title, Label value) cpuCard =
                CreateMetricCard("CPU", "-- °C / -- %");
            (AnimatedCardPanel card, Label title, Label value) gpuCard =
                CreateMetricCard("GPU", "-- °C / -- %");
            (Panel card, Label title, Label value) memoryCard =
                CreateMetricCard("RAM", "-- %");
            (Panel card, Label title, Label value) diskCard =
                CreateMetricCard("Disk", "-- / -- MB/s");

            cpuCardValue = cpuCard.value;
            cpuCardTitle = cpuCard.title;
            cpuCardPanel = cpuCard.card;
            gpuCardValue = gpuCard.value;
            gpuCardTitle = gpuCard.title;
            gpuCardPanel = gpuCard.card;
            memoryCardValue = memoryCard.value;
            diskCardValue = diskCard.value;

            metricCardsPanel.Controls.Add(cpuCard.card);
            metricCardsPanel.Controls.Add(gpuCard.card);
            metricCardsPanel.Controls.Add(memoryCard.card);
            metricCardsPanel.Controls.Add(diskCard.card);
            homeTabPage.Controls.Add(metricCardsPanel);
            metricCardsPanel.BringToFront();

            gpuTemperatureProgressBar = new ProgressBar
            {
                Location = new Point(30 + 190 + 18, 430),
                Maximum = 100,
                Size = new Size(165, 10),
                Style = ProgressBarStyle.Continuous,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            homeTabPage.Controls.Add(gpuTemperatureProgressBar);
            gpuTemperatureProgressBar.BringToFront();
            CreateCoreCards();
        }

        private void LayoutResponsiveControls()
        {
            if (metricCardsPanel is null ||
                homeTabPage is null ||
                chartsTabPage is null ||
                coreFlowPanel is null ||
                controlsPanel is null)
            {
                return;
            }

            const int contentMargin = 30;
            const int preferredContentWidth = 740;
            int contentWidth = Math.Min(
                preferredContentWidth,
                Math.Max(0, homeTabPage.ClientSize.Width - contentMargin * 2));
            int contentLeft = Math.Max(
                contentMargin,
                (homeTabPage.ClientSize.Width - contentWidth) / 2);

            metricCardsPanel.Location = new Point(contentLeft, 330);
            metricCardsPanel.Size = new Size(contentWidth, 105);

            gpuTemperatureProgressBar.Location = new Point(
                contentLeft + 208,
                430);

            coreFlowPanel.Location = new Point(contentLeft, 450);
            coreFlowPanel.Size = new Size(contentWidth, 145);

            int chartWidth = Math.Min(
                preferredContentWidth,
                Math.Max(0, chartsTabPage.ClientSize.Width - 32));
            int chartLeftMargin = Math.Max(
                4,
                (chartsTabPage.ClientSize.Width - chartWidth) / 2);
            foreach (Chart chart in historyCharts)
            {
                chart.Size = new Size(chartWidth, 220);
                chart.Margin = new Padding(chartLeftMargin, 4, 4, 4);
            }

            const int gaugeSize = 150;
            const int gaugeGap = 25;
            int gaugeGroupWidth = gaugeSize * 4 + gaugeGap * 3;
            int gaugeLeft = Math.Max(
                0,
                (homeTabPage.ClientSize.Width - gaugeGroupWidth) / 2);
            CircularProgressGauge[] gauges =
            {
                cpuTemperatureGauge,
                cpuUsageGauge,
                gpuTemperatureGauge,
                gpuUsageGauge
            };

            for (int index = 0; index < gauges.Length; index++)
            {
                gauges[index].Location = new Point(
                    gaugeLeft + index * (gaugeSize + gaugeGap),
                    112);
            }

            int controlsOffset = Math.Max(
                0,
                (controlsPanel.ClientSize.Width - 779) / 2 - 17);
            intervalLabel.Left = 217 + controlsOffset;
            intervalNumericUpDown.Left = 377 + controlsOffset;
            criticalTemperatureLabel.Left = 17 + controlsOffset;
            criticalTemperatureNumericUpDown.Left = 143 + controlsOffset;
            logIntervalLabel.Left = 17 + controlsOffset;
            logIntervalNumericUpDown.Left = 143 + controlsOffset;
            loggingCheckBox.Left = 240 + controlsOffset;
            exportLogButton.Left = 446 + controlsOffset;
            useTemperatureColorsCheckBox.Left = 640 + controlsOffset;
            startWithWindowsCheckBox.Left = 640 + controlsOffset;
            darkThemeCheckBox.Left = 640 + controlsOffset;
            toggleButton.Left = 514 + controlsOffset;
        }

        private void CreateCircularGauges()
        {
            temperatureLabel.Visible = false;
            temperatureCaptionLabel.Visible = false;
            progressCaptionLabel.Visible = false;
            temperatureProgressBar.Visible = false;
            gpuTemperatureProgressBar.Visible = false;

            cpuTemperatureGauge = CreateGauge(
                "CPU Sıcaklık",
                new Point(45, 112),
                100,
                "°C");
            cpuUsageGauge = CreateGauge(
                "CPU Kullanım",
                new Point(220, 112),
                100,
                "%");
            gpuTemperatureGauge = CreateGauge(
                "GPU Sıcaklık",
                new Point(395, 112),
                100,
                "°C");
            gpuUsageGauge = CreateGauge(
                "GPU Kullanım",
                new Point(570, 112),
                100,
                "%");
        }

        private CircularProgressGauge CreateGauge(
            string caption,
            Point location,
            float maximum,
            string unit)
        {
            var gauge = new CircularProgressGauge
            {
                Caption = caption,
                Location = location,
                Maximum = maximum,
                Unit = unit,
                Anchor = AnchorStyles.Top
            };
            homeTabPage.Controls.Add(gauge);
            gauge.BringToFront();
            return gauge;
        }

        private void CreateCoreCards()
        {
            coreFlowPanel = new FlowLayoutPanel
            {
                AutoScroll = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                FlowDirection = FlowDirection.LeftToRight,
                Location = new Point(30, 450),
                Padding = new Padding(8),
                Size = new Size(740, 145),
                WrapContents = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            homeTabPage.Controls.Add(coreFlowPanel);
            coreFlowPanel.BringToFront();
        }

        private void CreateHistoryChart()
        {
            (string name, Color color)[] definitions =
            {
                ("CPU sıcaklığı", Color.FromArgb(57, 255, 20)),
                ("CPU kullanımı", Color.FromArgb(0, 191, 255)),
                ("GPU sıcaklığı", Color.FromArgb(255, 170, 0)),
                ("GPU kullanımı", Color.FromArgb(180, 90, 255))
            };

            foreach ((string name, Color color) in definitions)
            {
                Chart chart = CreateHistoryChart(name, color);
                historyCharts.Add(chart);
                chartsPanel.Controls.Add(chart);
                historyChart ??= chart;
            }

            historyChartMenu = historyChart.ContextMenuStrip!;
        }

        private Chart CreateHistoryChart(string seriesName, Color color)
        {
            var chart = new Chart
            {
                BackColor = Color.White,
                AntiAliasing = AntiAliasingStyles.All,
                TextAntiAliasingQuality = TextAntiAliasingQuality.High,
                Size = new Size(740, 220),
                Margin = new Padding(4),
                Tag = seriesName
            };
            chart.ContextMenuStrip = CreateChartContextMenu(chart);
            ConfigureHistoryChart(chart, seriesName, color);
            return chart;
        }

        private ContextMenuStrip CreateChartContextMenu(Chart chart)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(
                "Son 1 dakika",
                null,
                (_, _) => chartHistoryController.SetWindow(60));
            menu.Items.Add(
                "Son 5 dakika",
                null,
                (_, _) => chartHistoryController.SetWindow(300));
            menu.Items.Add(
                "Son 15 dakika",
                null,
                (_, _) => chartHistoryController.SetWindow(900));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(
                "Grafiği PNG olarak dışa aktar",
                null,
                (_, _) => chartHistoryController.ExportPng(
                    this,
                    chart,
                    _ => statusLabel.Text = "Grafik PNG olarak dışa aktarıldı."));
            return menu;
        }

        private void ConfigureHistoryCharts()
        {
            foreach (Chart chart in historyCharts)
            {
                if (chart.Tag is string seriesName)
                {
                    ConfigureHistoryChart(
                        chart,
                        seriesName,
                        GetChartColor(seriesName));
                }
            }
        }

        private static void ConfigureHistoryChart(
            Chart chart,
            string seriesName,
            Color color)
        {
            chart.ChartAreas.Clear();
            chart.Series.Clear();
            chart.Legends.Clear();
            chart.Titles.Clear();

            var area = new ChartArea("History")
            {
                BackColor = Color.FromArgb(42, 42, 61),
                BackSecondaryColor = Color.FromArgb(30, 30, 46),
                BackGradientStyle = GradientStyle.TopBottom
            };
            area.AxisX.LabelStyle.Format = "HH:mm:ss";
            area.AxisX.LabelStyle.IsEndLabelVisible = true;
            area.AxisX.MajorGrid.LineColor = Color.FromArgb(226, 232, 240);
            area.AxisY.MajorGrid.LineColor = Color.FromArgb(226, 232, 240);
            area.AxisY.Minimum = 0;
            area.AxisY.Maximum = 100;
            area.AxisY.Interval = 10;
            area.AxisY.Title = "Değer";
            area.AxisX.Title = "Zaman";
            DateTime now = DateTime.Now;
            area.AxisX.Minimum = now.AddSeconds(-60).ToOADate();
            area.AxisX.Maximum = now.ToOADate();
            chart.ChartAreas.Add(area);

            chart.Titles.Add(seriesName);
            var series = new Series(seriesName)
            {
                ChartArea = "History",
                ChartType = SeriesChartType.Spline,
                BorderWidth = 2,
                Color = color,
                ShadowColor = Color.FromArgb(150, color),
                ShadowOffset = 2,
                XValueType = ChartValueType.DateTime,
                IsXValueIndexed = false,
                IsVisibleInLegend = true
            };
            chart.Series.Add(series);
        }

        private static Color GetChartColor(string seriesName)
        {
            return seriesName switch
            {
                "CPU sıcaklığı" => Color.FromArgb(57, 255, 20),
                "CPU kullanımı" => Color.FromArgb(0, 191, 255),
                "GPU sıcaklığı" => Color.FromArgb(255, 170, 0),
                _ => Color.FromArgb(180, 90, 255)
            };
        }

        private static float? GetAverageCoreLoad(
            IReadOnlyList<CoreMetric> cores)
        {
            float[] values = cores
                .Where(core => core.Load.HasValue)
                .Select(core => core.Load!.Value)
                .ToArray();

            return values.Length == 0
                ? null
                : values.Average();
        }

        private void UpdateCoreCards(IReadOnlyList<CoreMetric> cores)
        {
            foreach (CoreMetric core in cores)
            {
                if (!coreValueLabels.TryGetValue(core.Name, out Label[]? labels))
                {
                    labels = CreateCoreCard(core.Name);
                    coreValueLabels.Add(core.Name, labels);
                }

                labels[0].Text = FormatTemperature(core.Temperature);
                labels[1].Text = FormatPercentage(core.Load);
                labels[0].ForeColor = GetTemperatureColor(core.Temperature);
                labels[1].ForeColor = GetThemeForegroundColor();
            }
        }

        private Label[] CreateCoreCard(string coreName)
        {
            var card = new Panel
            {
                BackColor = GetThemeSurfaceColor(),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(4),
                Size = new Size(160, 58)
            };

            var nameLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = GetThemeForegroundColor(),
                Location = new Point(8, 6),
                Text = coreName
            };

            var temperatureValue = new Label
            {
                AutoSize = true,
                ForeColor = GetThemeForegroundColor(),
                Location = new Point(8, 29),
                Text = "-- °C"
            };

            var loadValue = new Label
            {
                AutoSize = true,
                ForeColor = GetThemeForegroundColor(),
                Location = new Point(78, 29),
                Text = "-- %"
            };

            card.Controls.Add(nameLabel);
            card.Controls.Add(temperatureValue);
            card.Controls.Add(loadValue);
            coreFlowPanel.Controls.Add(card);
            return new[] { temperatureValue, loadValue };
        }

        private static (AnimatedCardPanel card, Label title, Label value) CreateMetricCard(
            string title,
            string initialValue)
        {
            var card = new AnimatedCardPanel
            {
                BackColor = Color.FromArgb(42, 42, 61),
                NormalBackColor = Color.FromArgb(42, 42, 61),
                HoverBackColor = Color.FromArgb(58, 58, 82),
                Margin = new Padding(0, 0, 10, 0),
                Size = new Size(175, 95)
            };
            card.Region = CreateRoundedRegion(card.Size, 12);

            var titleLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(12, 10),
                Text = title
            };

            var valueLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Height = 48,
                Text = initialValue,
                TextAlign = ContentAlignment.MiddleCenter
            };

            card.Controls.Add(valueLabel);
            card.Controls.Add(titleLabel);
            return (card, titleLabel, valueLabel);
        }

        private static Region CreateRoundedRegion(Size size, int radius)
        {
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(0, 0, diameter, diameter, 180, 90);
            path.AddArc(size.Width - diameter, 0, diameter, diameter, 270, 90);
            path.AddArc(
                size.Width - diameter,
                size.Height - diameter,
                diameter,
                diameter,
                0,
                90);
            path.AddArc(0, size.Height - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return new Region(path);
        }

        private void UpdateMetricCards(HardwareMetrics metrics)
        {
            cpuCardTitle.Text = string.IsNullOrWhiteSpace(metrics.CpuName)
                ? "CPU"
                : metrics.CpuName;
            gpuCardTitle.Text = string.IsNullOrWhiteSpace(metrics.GpuName)
                ? "GPU"
                : metrics.GpuName;
            cpuCardValue.Text =
                $"{FormatTemperature(metrics.CpuTemperature)} / {FormatPercentage(metrics.CpuUsage)}";
            gpuCardValue.Text =
                $"{FormatTemperature(metrics.GpuTemperature)} / {FormatPercentage(metrics.GpuUsage)}";
            cpuCardValue.ForeColor = GetTemperatureColor(metrics.CpuTemperature);
            gpuCardValue.ForeColor = GetTemperatureColor(metrics.GpuTemperature);
            cpuTemperatureCritical = metrics.CpuTemperature is float cpuTemperature &&
                cpuTemperature > 80;
            gpuTemperatureCritical = metrics.GpuTemperature is float gpuTemperature &&
                gpuTemperature > 80;
            cpuCardPanel.SetPulse(cpuTemperatureCritical, pulseVisible);
            gpuCardPanel.SetPulse(gpuTemperatureCritical, pulseVisible);
            cpuTemperatureGauge.Value = metrics.CpuTemperature;
            cpuUsageGauge.Value = metrics.CpuUsage;
            gpuTemperatureGauge.Value = metrics.GpuTemperature;
            gpuUsageGauge.Value = metrics.GpuUsage;
            gpuTemperatureProgressBar.Value = Math.Clamp(
                (int)Math.Round(metrics.GpuTemperature ?? 0),
                0,
                gpuTemperatureProgressBar.Maximum);
            memoryCardValue.Text = FormatPercentage(metrics.MemoryUsage);
            diskCardValue.Text =
                $"{FormatRate(metrics.DiskRead)} / {FormatRate(metrics.DiskWrite)}";
        }

        private static string FormatTemperature(float? value)
        {
            return value is float temperature
                ? $"{temperature.ToString("F1", CultureInfo.GetCultureInfo("tr-TR"))} °C"
                : "-- °C";
        }

        private static string FormatPercentage(float? value)
        {
            return value is float percentage
                ? $"{percentage.ToString("F1", CultureInfo.GetCultureInfo("tr-TR"))} %"
                : "-- %";
        }

        private static string FormatRate(float? value)
        {
            return value is float rate
                ? $"{rate.ToString("F1", CultureInfo.GetCultureInfo("tr-TR"))} MB/s"
                : "--";
        }

        private void UpdateTemperatureColors(float temperature)
        {
            if (!useTemperatureColorsCheckBox.Checked)
            {
                ResetTemperatureColors();
                return;
            }

            Color temperatureColor = GetTemperatureColor(temperature);

            temperatureLabel.ForeColor = temperatureColor;
            temperatureProgressBar.ForeColor = temperatureColor;
        }

        private Color GetTemperatureColor(float? temperature)
        {
            if (!useTemperatureColorsCheckBox.Checked || temperature is not float value)
            {
                return GetThemeForegroundColor();
            }

            if (value < 60)
            {
                return Color.SeaGreen;
            }

            return value <= 80
                ? Color.DarkOrange
                : Color.Firebrick;
        }

        private Color GetThemeForegroundColor()
        {
            return darkThemeCheckBox.Checked
                ? Color.FromArgb(241, 241, 245)
                : Color.FromArgb(15, 23, 42);
        }

        private Color GetThemeSurfaceColor()
        {
            return darkThemeCheckBox.Checked
                ? Color.FromArgb(42, 42, 61)
                : Color.FromArgb(248, 250, 252);
        }

        private void UpdateCoreCardColors()
        {
            foreach (Label[] labels in coreValueLabels.Values)
            {
                labels[0].ForeColor = GetTemperatureColor(
                    ParseTemperature(labels[0].Text));
                labels[1].ForeColor = GetThemeForegroundColor();
            }
        }

        private static float? ParseTemperature(string text)
        {
            string value = text.Replace("°C", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Trim();
            return float.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.GetCultureInfo("tr-TR"),
                out float temperature)
                ? temperature
                : null;
        }

        private void ResetTemperatureColors()
        {
            temperatureLabel.ForeColor = GetThemeForegroundColor();
            temperatureProgressBar.ForeColor = SystemColors.Highlight;
        }

        private static string GetProcessorName()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name FROM Win32_Processor");

                foreach (ManagementObject item in searcher.Get())
                {
                    if (item["Name"] is string name && !string.IsNullOrWhiteSpace(name))
                    {
                        return name.Trim();
                    }
                }
            }
            catch (Exception ex) when (ex is ManagementException or UnauthorizedAccessException)
            {
                // WMI kullanılamadığında işletim sistemi değişkenine geçilir.
            }

            return Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")
                ?? "Bilinmeyen işlemci";
        }
    }
}
