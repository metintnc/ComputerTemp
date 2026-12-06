using System.Drawing.Drawing2D;
using System.Globalization;
using System.Management;
using System.Windows.Forms.DataVisualization.Charting;
using Microsoft.Win32;

namespace Temp
{
    public partial class Form1 : Form
    {
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
        private const int MaxContentWidth = 1200;
        private const int PageHorizontalPadding = 24;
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

        private readonly HardwareMonitor hardwareMonitor;
        private readonly Logger logger;
        private readonly AppSettings appSettings;
        private readonly SafetyMonitor safetyMonitor;
        private readonly MovingAverage cpuTemperatureAverage = new(5);
        private readonly MonitoringCoordinator monitoringCoordinator;
        private readonly System.Windows.Forms.Timer pulseTimer = new() { Interval = 180 };
        private readonly List<Chart> historyCharts = new();
        private readonly Dictionary<string, CoreCardWidgets> coreCards = new(StringComparer.OrdinalIgnoreCase);

        private ChartHistoryController chartHistoryController = null!;
        private WidgetController widgetController = null!;
        private HardwareMetrics? lastMetrics;
        private DateTime? lastLogUtc;
        private bool resourcesDisposed;
        private bool cpuTemperatureCritical;
        private bool gpuTemperatureCritical;
        private bool pulseVisible;
        private bool isChartsTabActive;
        private bool isLayingOut;
        private bool suppressSettingEvents;
        private bool uiInitialized;
        private double activeChartWindowSeconds = 60;
        private Point titleDragStart;
        private bool titleDragging;

        // Top chrome & header
        private DoubleBufferedPanel chromePanel = null!;
        private Panel headerDivider = null!;
        private ModernButton minimizeButton = null!;
        private ModernButton maximizeButton = null!;
        private ModernButton closeButton = null!;
        private IconBadgeBox headerIconBox = null!;
        private Label headerTitleLabel = null!;
        private StatusPillBadge liveStatusBadge = null!;
        private Label hardwareSubtitleLabel = null!;
        private AnimatedCardPanel tabSegmentContainer = null!;
        private ModernButton tabHomeButton = null!;
        private ModernButton tabChartsButton = null!;
        private ModernButton toggleMonitorButton = null!;
        private ModernButton exportJsonButton = null!;

        // Tab containers & footer
        private DoubleBufferedPanel contentHostPanel = null!;
        private DoubleBufferedPanel homeScrollPanel = null!;
        private DoubleBufferedPanel homeContentContainer = null!;
        private DoubleBufferedPanel chartsScrollPanel = null!;
        private DoubleBufferedPanel chartsContentContainer = null!;
        private DoubleBufferedPanel footerPanel = null!;
        private Panel footerDivider = null!;
        private Label footerStatusLabel = null!;
        private Label footerUpdatedLabel = null!;

        // Section 1: 4 Gauge cards
        private AnimatedCardPanel cpuTempCard = null!;
        private IconBadgeBox cpuTempIcon = null!;
        private Label cpuTempTitle = null!;
        private StatusPillBadge cpuTempBadge = null!;
        private CircularProgressGauge cpuTemperatureGauge = null!;
        private Panel cpuTempDivider = null!;
        private Label cpuTempFooterLeft = null!;
        private Label cpuTempFooterRight = null!;

        private AnimatedCardPanel cpuUsageCard = null!;
        private IconBadgeBox cpuUsageIcon = null!;
        private Label cpuUsageTitle = null!;
        private StatusPillBadge cpuUsageBadge = null!;
        private CircularProgressGauge cpuUsageGauge = null!;
        private Panel cpuUsageDivider = null!;
        private Label cpuUsageFooterLeft = null!;
        private Label cpuUsageFooterRight = null!;

        private AnimatedCardPanel gpuTempCard = null!;
        private IconBadgeBox gpuTempIcon = null!;
        private Label gpuTempTitle = null!;
        private StatusPillBadge gpuTempBadge = null!;
        private CircularProgressGauge gpuTemperatureGauge = null!;
        private Panel gpuTempDivider = null!;
        private Label gpuTempFooterLeft = null!;
        private Label gpuTempFooterRight = null!;

        private AnimatedCardPanel gpuUsageCard = null!;
        private IconBadgeBox gpuUsageIcon = null!;
        private Label gpuUsageTitle = null!;
        private StatusPillBadge gpuUsageBadge = null!;
        private CircularProgressGauge gpuUsageGauge = null!;
        private Panel gpuUsageDivider = null!;
        private Label gpuUsageFooterLeft = null!;
        private Label gpuUsageFooterRight = null!;

        // Section 2: RAM & Disk
        private AnimatedCardPanel ramCard = null!;
        private IconBadgeBox ramIconBox = null!;
        private Label ramTitleLabel = null!;
        private Label ramSubtitleLabel = null!;
        private Label ramPercentLabel = null!;
        private RoundedProgressBar ramProgressBar = null!;
        private Label ramStatusLabel = null!;
        private Label ramCapacityLabel = null!;

        private AnimatedCardPanel diskCard = null!;
        private IconBadgeBox diskIconBox = null!;
        private Label diskTitleLabel = null!;
        private Label diskSubtitleLabel = null!;
        private Label diskHeadlineLabel = null!;
        private RoundedProgressBar diskProgressBar = null!;
        private Label diskDetailLabel = null!;
        private Label diskStatusLabel = null!;

        // Section 3: CPU Cores
        private AnimatedCardPanel coresSectionCard = null!;
        private Label coresTitleLabel = null!;
        private Label coresSubtitleLabel = null!;
        private Panel coresCriticalDot = null!;
        private Label coresCriticalLegendLabel = null!;
        private Panel coresUsageDot = null!;
        private Label coresUsageLegendLabel = null!;
        private DoubleBufferedPanel coresGridPanel = null!;
        private Label coresEmptyLabel = null!;

        // Section 4: Settings & Preferences
        private AnimatedCardPanel thresholdCard = null!;
        private Label thresholdTitleLabel = null!;
        private Label criticalInputLabel = null!;
        private RoundedInputBox criticalInputBox = null!;
        private Label refreshInputLabel = null!;
        private RoundedInputBox refreshInputBox = null!;
        private Label logInputLabel = null!;
        private RoundedInputBox logInputBox = null!;

        private AnimatedCardPanel preferencesCard = null!;
        private Label preferencesTitleLabel = null!;
        private PreferenceTile loggingTile = null!;
        private PreferenceTile temperatureColorsTile = null!;
        private PreferenceTile startWithWindowsTile = null!;
        private PreferenceTile darkThemeTile = null!;

        // Tab 2: Charts
        private Label chartsSectionTitleLabel = null!;
        private AnimatedCardPanel chartWindowSegment = null!;
        private ModernButton window1MinButton = null!;
        private ModernButton window5MinButton = null!;
        private ModernButton window15MinButton = null!;
        private AnimatedCardPanel tempChartCard = null!;
        private Label tempChartTitleLabel = null!;
        private Label tempChartReadoutLabel = null!;
        private ModernButton tempChartExportButton = null!;
        private Panel tempChartCpuDot = null!;
        private Label tempChartCpuLegend = null!;
        private Panel tempChartGpuDot = null!;
        private Label tempChartGpuLegend = null!;
        private Chart temperatureHistoryChart = null!;

        private AnimatedCardPanel usageChartCard = null!;
        private Label usageChartTitleLabel = null!;
        private Label usageChartReadoutLabel = null!;
        private ModernButton usageChartExportButton = null!;
        private Panel usageChartCpuDot = null!;
        private Label usageChartCpuLegend = null!;
        private Panel usageChartGpuDot = null!;
        private Label usageChartGpuLegend = null!;
        private Chart usageHistoryChart = null!;

        // Compact Floating Widget overlay
        private AnimatedCardPanel widgetOverlayPanel = null!;
        private Label widgetTitleLabel = null!;
        private ModernButton widgetRestoreButton = null!;
        private Label widgetCpuValueLabel = null!;
        private Label widgetGpuValueLabel = null!;
        private Label widgetRamValueLabel = null!;

        private string detectedCpuName = "İşlemci";
        private string detectedGpuName = "GPU bekleniyor";

        public Form1()
        {
            InitializeComponent();
            SuspendLayout();

            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(920, 680);
            Size = new Size(1240, 920);
            Padding = new Padding(1);

            RemoveLegacyDesignerControls();
            BuildModernShell();
            BuildHomeDashboard();
            BuildChartsDashboard();
            BuildWidgetOverlay();

            appSettings = AppSettings.Load(out string? settingsError);
            hardwareMonitor = new HardwareMonitor();
            monitoringCoordinator = new MonitoringCoordinator(
                hardwareMonitor.ReadMetrics,
                metrics => InvokeOnUi(() => ApplyMetricsToUi(metrics)),
                error => HandleMonitoringError(error));
            logger = new Logger();
            safetyMonitor = new SafetyMonitor(
                (float)Math.Clamp(appSettings.SafetyTemperatureCelsius, 85M, 115M),
                TimeSpan.FromSeconds(Math.Clamp(appSettings.SafetyDurationSeconds, 5, 3600)),
                appSettings.SafetyAction,
                appSettings.SafetyExecutablePath,
                appSettings.SafetyTestMode);

            suppressSettingEvents = true;
            intervalNumericUpDown.Value = Math.Clamp(
                appSettings.RefreshIntervalSeconds,
                intervalNumericUpDown.Minimum,
                intervalNumericUpDown.Maximum);
            criticalTemperatureNumericUpDown.Value = Math.Clamp(
                appSettings.CriticalTemperatureCelsius,
                criticalTemperatureNumericUpDown.Minimum,
                criticalTemperatureNumericUpDown.Maximum);
            temperatureColorsTile.Toggle.Checked = appSettings.UseTemperatureColors;
            startWithWindowsTile.Toggle.Checked = appSettings.StartWithWindows;
            darkThemeTile.Toggle.Checked = appSettings.Theme == ThemeMode.Dark;
            suppressSettingEvents = false;

            detectedCpuName = GetProcessorName();
            hardwareSubtitleLabel.Text = $"{detectedCpuName} • {detectedGpuName}";
            cpuTempFooterLeft.Text = ShortenHardwareName(detectedCpuName);

            chartHistoryController = new ChartHistoryController(historyCharts);
            widgetController = new WidgetController(
                this,
                trayIcon,
                showHideMenuItem,
                widgetModeMenuItem,
                SetWidgetModeLayout);

            criticalTemperatureNumericUpDown.ValueChanged += criticalTemperatureNumericUpDown_ValueChanged;
            pulseTimer.Tick += pulseTimer_Tick;
            pulseTimer.Start();

            uiInitialized = true;
            UpdateThresholdTexts();
            ApplySelectedTheme();
            UpdateMonitoringStatusVisuals();
            widgetController.AddDragHandlers(this);

            Load += Form1_Load;
            FormClosing += form1_FormClosing;

            ResumeLayout(false);
            LayoutDashboard();
        }

        private ThemeMode CurrentThemeMode =>
            (darkThemeTile?.Toggle?.Checked ?? true) ? ThemeMode.Dark : ThemeMode.Light;

        private ThemePalette CurrentPalette => ThemePalette.Get(CurrentThemeMode);

        private void RemoveLegacyDesignerControls()
        {
            Control[] legacyControls =
            {
                headerPanel,
                controlsPanel,
                statusLabel,
                temperatureLabel,
                temperatureCaptionLabel,
                temperatureProgressBar,
                progressCaptionLabel
            };

            foreach (Control control in legacyControls)
            {
                Controls.Remove(control);
            }

            // Re-parent the 3 designer NumericUpDown controls out of controlsPanel
            controlsPanel.Controls.Remove(criticalTemperatureNumericUpDown);
            controlsPanel.Controls.Remove(intervalNumericUpDown);
            controlsPanel.Controls.Remove(logIntervalNumericUpDown);
        }

        private void BuildModernShell()
        {
            // Header / Top App Bar
            chromePanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Top,
                Height = 104
            };
            headerDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1
            };

            minimizeButton = new ModernButton
            {
                Variant = ButtonVariant.WindowControl,
                Glyph = VectorGlyphKind.Minimize,
                CornerRadius = 6,
                Size = new Size(34, 26),
                TabStop = false,
                AccessibleName = "Pencereyi küçült"
            };
            maximizeButton = new ModernButton
            {
                Variant = ButtonVariant.WindowControl,
                Glyph = VectorGlyphKind.Maximize,
                CornerRadius = 6,
                Size = new Size(34, 26),
                TabStop = false,
                AccessibleName = "Pencereyi büyüt"
            };
            closeButton = new ModernButton
            {
                Variant = ButtonVariant.WindowClose,
                Glyph = VectorGlyphKind.Close,
                CornerRadius = 6,
                Size = new Size(34, 26),
                TabStop = false,
                AccessibleName = "Uygulamayı kapat"
            };

            minimizeButton.Click += (_, _) => WindowState = FormWindowState.Minimized;
            maximizeButton.Click += (_, _) => ToggleMaximizedState();
            closeButton.Click += (_, _) => Close();

            headerIconBox = new IconBadgeBox
            {
                Size = new Size(44, 44),
                CornerRadius = 12,
                Glyph = VectorGlyphKind.Monitoring,
                GlyphPadding = 10,
                ShowBorder = true
            };

            headerTitleLabel = new Label
            {
                AutoSize = true,
                Font = UiFonts.HeadlineLg,
                Text = "Sistem Monitörü"
            };

            liveStatusBadge = new StatusPillBadge
            {
                ShowDot = true,
                Text = "Duraklatıldı"
            };

            hardwareSubtitleLabel = new Label
            {
                AutoEllipsis = true,
                Font = UiFonts.BodySm,
                Text = "İşlemci okunuyor..."
            };

            tabSegmentContainer = new AnimatedCardPanel
            {
                CornerRadius = 12,
                BorderWidth = 1,
                Size = new Size(220, 42)
            };

            tabHomeButton = new ModernButton
            {
                Variant = ButtonVariant.TabActive,
                Glyph = VectorGlyphKind.Dashboard,
                CornerRadius = 8,
                Text = "Ana Sayfa",
                Size = new Size(106, 32)
            };
            tabChartsButton = new ModernButton
            {
                Variant = ButtonVariant.TabInactive,
                Glyph = VectorGlyphKind.ShowChart,
                CornerRadius = 8,
                Text = "Grafikler",
                Size = new Size(100, 32)
            };
            tabHomeButton.Click += (_, _) => SwitchTab(chartsActive: false);
            tabChartsButton.Click += (_, _) => SwitchTab(chartsActive: true);
            tabSegmentContainer.Controls.Add(tabHomeButton);
            tabSegmentContainer.Controls.Add(tabChartsButton);

            toggleMonitorButton = new ModernButton
            {
                Variant = ButtonVariant.Secondary,
                Glyph = VectorGlyphKind.PlayCircle,
                CornerRadius = 8,
                Text = "Başlat",
                Size = new Size(108, 38)
            };
            toggleMonitorButton.Click += toggleButton_Click;

            exportJsonButton = new ModernButton
            {
                Variant = ButtonVariant.Primary,
                Glyph = VectorGlyphKind.Download,
                CornerRadius = 8,
                Text = "JSON Dışa Aktar",
                Size = new Size(148, 38)
            };
            exportJsonButton.Click += exportLogButton_Click;

            chromePanel.Controls.AddRange(new Control[]
            {
                headerDivider,
                minimizeButton,
                maximizeButton,
                closeButton,
                headerIconBox,
                headerTitleLabel,
                liveStatusBadge,
                hardwareSubtitleLabel,
                tabSegmentContainer,
                toggleMonitorButton,
                exportJsonButton
            });

            AttachWindowDragEvents(chromePanel);
            AttachWindowDragEvents(headerIconBox);
            AttachWindowDragEvents(headerTitleLabel);
            AttachWindowDragEvents(hardwareSubtitleLabel);

            // Footer status bar
            footerPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Bottom,
                Height = 46
            };
            footerDivider = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1
            };
            footerStatusLabel = new Label
            {
                AutoEllipsis = true,
                Font = UiFonts.BodySm,
                Text = "Ölçüm başlatılmadı.",
                TextAlign = ContentAlignment.MiddleLeft
            };
            footerUpdatedLabel = new Label
            {
                Font = UiFonts.MonoSm,
                Text = "Son güncelleme: --:--:--",
                TextAlign = ContentAlignment.MiddleRight
            };
            footerPanel.Controls.AddRange(new Control[]
            {
                footerDivider,
                footerStatusLabel,
                footerUpdatedLabel
            });

            // Main content host
            contentHostPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill
            };

            homeScrollPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };
            homeContentContainer = new DoubleBufferedPanel();
            homeScrollPanel.Controls.Add(homeContentContainer);

            chartsScrollPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Visible = false
            };
            chartsContentContainer = new DoubleBufferedPanel();
            chartsScrollPanel.Controls.Add(chartsContentContainer);

            contentHostPanel.Controls.Add(homeScrollPanel);
            contentHostPanel.Controls.Add(chartsScrollPanel);

            Controls.Add(contentHostPanel);
            Controls.Add(footerPanel);
            Controls.Add(chromePanel);
        }

        private void BuildHomeDashboard()
        {
            // Section 1: 4 Gauge Cards
            (cpuTempCard, cpuTempIcon, cpuTempTitle, cpuTempBadge, cpuTemperatureGauge, cpuTempDivider, cpuTempFooterLeft, cpuTempFooterRight) =
                CreateGaugeCard(VectorGlyphKind.Thermostat, "CPU Sıcaklık", "°C", "Eşik: 85°C", "Intel Core", "--");

            (cpuUsageCard, cpuUsageIcon, cpuUsageTitle, cpuUsageBadge, cpuUsageGauge, cpuUsageDivider, cpuUsageFooterLeft, cpuUsageFooterRight) =
                CreateGaugeCard(VectorGlyphKind.CpuChip, "CPU Kullanım", "%", "Toplam Yük", "Çekirdekler", "-- %");

            (gpuTempCard, gpuTempIcon, gpuTempTitle, gpuTempBadge, gpuTemperatureGauge, gpuTempDivider, gpuTempFooterLeft, gpuTempFooterRight) =
                CreateGaugeCard(VectorGlyphKind.Thermostat, "GPU Sıcaklık", "°C", "Eşik: 85°C", "GPU", "--");

            (gpuUsageCard, gpuUsageIcon, gpuUsageTitle, gpuUsageBadge, gpuUsageGauge, gpuUsageDivider, gpuUsageFooterLeft, gpuUsageFooterRight) =
                CreateGaugeCard(VectorGlyphKind.Speed, "GPU Kullanım", "%", "Grafik Yükü", "GPU Çekirdeği", "-- %");

            // Section 2: RAM & Disk
            ramCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            ramIconBox = new IconBadgeBox
            {
                Size = new Size(40, 40),
                CornerRadius = 10,
                Glyph = VectorGlyphKind.MemoryRam,
                GlyphPadding = 9,
                ShowBorder = false
            };
            ramTitleLabel = new Label { AutoSize = true, Font = UiFonts.TitleMd, Text = "RAM Kullanımı" };
            ramSubtitleLabel = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "Fiziksel bellek doluluk oranı" };
            ramPercentLabel = new Label { Font = UiFonts.MonoLg, Text = "-- %", TextAlign = ContentAlignment.MiddleRight };
            ramProgressBar = new RoundedProgressBar { Height = 10 };
            ramStatusLabel = new Label { AutoEllipsis = true, Font = UiFonts.BodySm, Text = "Sensör verisi bekleniyor" };
            ramCapacityLabel = new Label { Font = UiFonts.BodySm, Text = "-- / -- GB", TextAlign = ContentAlignment.MiddleRight };
            ramCard.Controls.AddRange(new Control[]
            {
                ramIconBox, ramTitleLabel, ramSubtitleLabel, ramPercentLabel,
                ramProgressBar, ramStatusLabel, ramCapacityLabel
            });

            diskCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            diskIconBox = new IconBadgeBox
            {
                Size = new Size(40, 40),
                CornerRadius = 10,
                Glyph = VectorGlyphKind.HardDrive,
                GlyphPadding = 9,
                ShowBorder = false
            };
            diskTitleLabel = new Label { AutoSize = true, Font = UiFonts.TitleMd, Text = "Disk" };
            diskSubtitleLabel = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "Okunabilir kapasite özeti" };
            diskHeadlineLabel = new Label { Font = UiFonts.MonoLg, Text = "-- GB", TextAlign = ContentAlignment.MiddleRight };
            diskProgressBar = new RoundedProgressBar { Height = 10 };
            diskDetailLabel = new Label { AutoEllipsis = true, Font = UiFonts.BodySm, Text = "Kapasite okunuyor..." };
            diskStatusLabel = new Label { Font = UiFonts.BodySm, Text = "Sağlıklı", TextAlign = ContentAlignment.MiddleRight };
            diskCard.Controls.AddRange(new Control[]
            {
                diskIconBox, diskTitleLabel, diskSubtitleLabel, diskHeadlineLabel,
                diskProgressBar, diskDetailLabel, diskStatusLabel
            });

            // Section 3: CPU Cores
            coresSectionCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            coresTitleLabel = new Label { AutoSize = true, Font = UiFonts.HeadlineMd, Text = "CPU Çekirdekleri" };
            coresSubtitleLabel = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "Mantıksal çekirdeklerin anlık sıcaklık ve yük dağılımı" };
            coresCriticalDot = new Panel { Size = new Size(10, 10) };
            coresCriticalLegendLabel = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "Kritik (≥ 85°C)" };
            coresUsageDot = new Panel { Size = new Size(10, 10) };
            coresUsageLegendLabel = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "Kullanım %" };
            coresGridPanel = new DoubleBufferedPanel();
            coresEmptyLabel = new Label
            {
                Font = UiFonts.BodyMd,
                Text = "Çekirdek verileri izleme başlatıldığında görünecektir.",
                TextAlign = ContentAlignment.MiddleCenter
            };
            coresGridPanel.Controls.Add(coresEmptyLabel);
            coresSectionCard.Controls.AddRange(new Control[]
            {
                coresTitleLabel, coresSubtitleLabel,
                coresCriticalDot, coresCriticalLegendLabel,
                coresUsageDot, coresUsageLegendLabel,
                coresGridPanel
            });

            // Section 4: Thresholds & Preferences
            thresholdCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            thresholdTitleLabel = new Label { AutoSize = true, Font = UiFonts.HeadlineMd, Text = "Eşik ve Zamanlama" };
            criticalInputLabel = new Label { AutoSize = true, Font = UiFonts.LabelSm, Text = "Kritik sıcaklık (°C)" };
            criticalInputBox = new RoundedInputBox(criticalTemperatureNumericUpDown);
            refreshInputLabel = new Label { AutoSize = true, Font = UiFonts.LabelSm, Text = "Yenileme (saniye)" };
            refreshInputBox = new RoundedInputBox(intervalNumericUpDown);
            logInputLabel = new Label { AutoSize = true, Font = UiFonts.LabelSm, Text = "Log (saniye)" };
            logInputBox = new RoundedInputBox(logIntervalNumericUpDown);
            thresholdCard.Controls.AddRange(new Control[]
            {
                thresholdTitleLabel,
                criticalInputLabel, criticalInputBox,
                refreshInputLabel, refreshInputBox,
                logInputLabel, logInputBox
            });

            preferencesCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            preferencesTitleLabel = new Label { AutoSize = true, Font = UiFonts.HeadlineMd, Text = "Sistem Tercihleri" };
            loggingTile = new PreferenceTile("Loglamayı etkinleştir");
            temperatureColorsTile = new PreferenceTile("Sıcaklık renkleri");
            startWithWindowsTile = new PreferenceTile("Windows ile başlat");
            darkThemeTile = new PreferenceTile("Koyu tema");

            temperatureColorsTile.Toggle.CheckedChanged += useTemperatureColorsToggle_CheckedChanged;
            startWithWindowsTile.Toggle.CheckedChanged += startWithWindowsToggle_CheckedChanged;
            darkThemeTile.Toggle.CheckedChanged += darkThemeToggle_CheckedChanged;

            preferencesCard.Controls.AddRange(new Control[]
            {
                preferencesTitleLabel,
                loggingTile.Container,
                temperatureColorsTile.Container,
                startWithWindowsTile.Container,
                darkThemeTile.Container
            });

            homeContentContainer.Controls.AddRange(new Control[]
            {
                cpuTempCard, cpuUsageCard, gpuTempCard, gpuUsageCard,
                ramCard, diskCard,
                coresSectionCard,
                thresholdCard, preferencesCard
            });
        }

        private (
            AnimatedCardPanel Card,
            IconBadgeBox Icon,
            Label Title,
            StatusPillBadge Badge,
            CircularProgressGauge Gauge,
            Panel Divider,
            Label FooterLeft,
            Label FooterRight)
            CreateGaugeCard(
                VectorGlyphKind glyph,
                string title,
                string unit,
                string subText,
                string footerLeft,
                string footerRight)
        {
            var card = new AnimatedCardPanel
            {
                CornerRadius = 16,
                BorderWidth = 1
            };
            var icon = new IconBadgeBox
            {
                Size = new Size(22, 22),
                CornerRadius = 4,
                Glyph = glyph,
                GlyphPadding = 1,
                ShowBorder = false
            };
            var titleLabel = new Label
            {
                AutoEllipsis = true,
                Font = UiFonts.TitleMd,
                Text = title
            };
            var badge = new StatusPillBadge
            {
                ShowDot = false,
                Text = "Hazır"
            };
            var gauge = new CircularProgressGauge
            {
                Caption = title,
                Maximum = 100F,
                Unit = unit,
                SubText = subText,
                RingThickness = 10F,
                Size = new Size(136, 136)
            };
            var divider = new Panel { Height = 1 };
            var leftLabel = new Label
            {
                AutoEllipsis = true,
                Font = UiFonts.BodySm,
                Text = footerLeft,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var rightLabel = new Label
            {
                Font = UiFonts.LabelSm,
                Text = footerRight,
                TextAlign = ContentAlignment.MiddleRight
            };

            card.Controls.AddRange(new Control[]
            {
                icon, titleLabel, badge, gauge, divider, leftLabel, rightLabel
            });

            return (card, icon, titleLabel, badge, gauge, divider, leftLabel, rightLabel);
        }

        private void BuildChartsDashboard()
        {
            chartsSectionTitleLabel = new Label
            {
                AutoSize = true,
                Font = UiFonts.HeadlineMd,
                Text = "Donanım Zaman Serisi"
            };

            chartWindowSegment = new AnimatedCardPanel
            {
                CornerRadius = 10,
                BorderWidth = 1,
                Size = new Size(246, 38)
            };

            window1MinButton = new ModernButton
            {
                Variant = ButtonVariant.TabActive,
                CornerRadius = 7,
                Font = UiFonts.BodySm,
                Text = "Son 1 dk",
                Size = new Size(78, 30)
            };
            window5MinButton = new ModernButton
            {
                Variant = ButtonVariant.TabInactive,
                CornerRadius = 7,
                Font = UiFonts.BodySm,
                Text = "Son 5 dk",
                Size = new Size(78, 30)
            };
            window15MinButton = new ModernButton
            {
                Variant = ButtonVariant.TabInactive,
                CornerRadius = 7,
                Font = UiFonts.BodySm,
                Text = "Son 15 dk",
                Size = new Size(80, 30)
            };

            window1MinButton.Click += (_, _) => SelectChartWindow(60);
            window5MinButton.Click += (_, _) => SelectChartWindow(300);
            window15MinButton.Click += (_, _) => SelectChartWindow(900);
            chartWindowSegment.Controls.AddRange(new Control[]
            {
                window1MinButton,
                window5MinButton,
                window15MinButton
            });

            // Temperature History Chart Card
            tempChartCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            tempChartTitleLabel = new Label
            {
                AutoEllipsis = true,
                Font = UiFonts.HeadlineMd,
                Text = "CPU & GPU Sıcaklık Geçmişi"
            };
            tempChartReadoutLabel = new Label
            {
                Font = UiFonts.MonoSm,
                Text = "-- °C / -- °C",
                TextAlign = ContentAlignment.MiddleRight
            };
            tempChartExportButton = new ModernButton
            {
                Variant = ButtonVariant.Ghost,
                Glyph = VectorGlyphKind.Download,
                CornerRadius = 6,
                Size = new Size(30, 28),
                AccessibleName = "Sıcaklık grafiğini PNG olarak dışa aktar"
            };
            tempChartCpuDot = new Panel { Size = new Size(10, 10) };
            tempChartCpuLegend = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "CPU Sıcaklığı" };
            tempChartGpuDot = new Panel { Size = new Size(10, 10) };
            tempChartGpuLegend = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "GPU Sıcaklığı" };

            temperatureHistoryChart = CreateCombinedChart(
                "CPU sıcaklığı",
                ThemePalette.SemanticCritical,
                "GPU sıcaklığı",
                ThemePalette.SemanticWarning,
                "°C",
                110D,
                includeThresholdLine: true);
            tempChartExportButton.Click += (_, _) => chartHistoryController.ExportPng(
                this,
                temperatureHistoryChart,
                _ => footerStatusLabel.Text = "Sıcaklık grafiği PNG olarak dışa aktarıldı.");

            tempChartCard.Controls.AddRange(new Control[]
            {
                tempChartTitleLabel,
                tempChartReadoutLabel,
                tempChartExportButton,
                tempChartCpuDot,
                tempChartCpuLegend,
                tempChartGpuDot,
                tempChartGpuLegend,
                temperatureHistoryChart
            });

            // Usage History Chart Card
            usageChartCard = new AnimatedCardPanel { CornerRadius = 16, BorderWidth = 1 };
            usageChartTitleLabel = new Label
            {
                AutoEllipsis = true,
                Font = UiFonts.HeadlineMd,
                Text = "CPU & GPU Kullanım Geçmişi"
            };
            usageChartReadoutLabel = new Label
            {
                Font = UiFonts.MonoSm,
                Text = "-- % / -- %",
                TextAlign = ContentAlignment.MiddleRight
            };
            usageChartExportButton = new ModernButton
            {
                Variant = ButtonVariant.Ghost,
                Glyph = VectorGlyphKind.Download,
                CornerRadius = 6,
                Size = new Size(30, 28),
                AccessibleName = "Kullanım grafiğini PNG olarak dışa aktar"
            };
            usageChartCpuDot = new Panel { Size = new Size(10, 10) };
            usageChartCpuLegend = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "CPU Kullanımı" };
            usageChartGpuDot = new Panel { Size = new Size(10, 10) };
            usageChartGpuLegend = new Label { AutoSize = true, Font = UiFonts.BodySm, Text = "GPU Kullanımı" };

            usageHistoryChart = CreateCombinedChart(
                "CPU kullanımı",
                CurrentPalette.Primary,
                "GPU kullanımı",
                ThemePalette.SemanticSuccess,
                "%",
                100D,
                includeThresholdLine: false);
            usageChartExportButton.Click += (_, _) => chartHistoryController.ExportPng(
                this,
                usageHistoryChart,
                _ => footerStatusLabel.Text = "Kullanım grafiği PNG olarak dışa aktarıldı.");

            usageChartCard.Controls.AddRange(new Control[]
            {
                usageChartTitleLabel,
                usageChartReadoutLabel,
                usageChartExportButton,
                usageChartCpuDot,
                usageChartCpuLegend,
                usageChartGpuDot,
                usageChartGpuLegend,
                usageHistoryChart
            });

            historyCharts.Add(temperatureHistoryChart);
            historyCharts.Add(usageHistoryChart);

            chartsContentContainer.Controls.AddRange(new Control[]
            {
                chartsSectionTitleLabel,
                chartWindowSegment,
                tempChartCard,
                usageChartCard
            });
        }

        private Chart CreateCombinedChart(
            string primarySeriesName,
            Color primaryColor,
            string secondarySeriesName,
            Color secondaryColor,
            string yAxisUnit,
            double yMaximum,
            bool includeThresholdLine)
        {
            var chart = new Chart
            {
                AntiAliasing = AntiAliasingStyles.All,
                TextAntiAliasingQuality = TextAntiAliasingQuality.High
            };
            chart.ContextMenuStrip = CreateChartContextMenu(chart);

            var area = new ChartArea("History");
            area.AxisX.LabelStyle.Format = "HH:mm:ss";
            area.AxisX.LabelStyle.Font = UiFonts.BodySm;
            area.AxisX.LabelStyle.IsEndLabelVisible = true;
            area.AxisY.LabelStyle.Font = UiFonts.BodySm;
            area.AxisY.LabelStyle.Format = $"0'{yAxisUnit}'";
            area.AxisY.Minimum = 0;
            area.AxisY.Maximum = yMaximum;
            area.AxisY.Interval = yMaximum > 100 ? 25 : 20;
            DateTime now = DateTime.Now;
            area.AxisX.Minimum = now.AddSeconds(-60).ToOADate();
            area.AxisX.Maximum = now.ToOADate();

            if (includeThresholdLine)
            {
                var thresholdLine = new StripLine
                {
                    IntervalOffset = 85D,
                    StripWidth = 0D,
                    BorderColor = ThemePalette.SemanticCritical,
                    BorderDashStyle = ChartDashStyle.Dash,
                    BorderWidth = 1
                };
                area.AxisY.StripLines.Add(thresholdLine);
            }

            chart.ChartAreas.Add(area);
            chart.Series.Add(CreateSplineSeries(primarySeriesName, primaryColor));
            chart.Series.Add(CreateSplineSeries(secondarySeriesName, secondaryColor));
            return chart;
        }

        private static Series CreateSplineSeries(string seriesName, Color color)
        {
            return new Series(seriesName)
            {
                ChartArea = "History",
                ChartType = SeriesChartType.Spline,
                BorderWidth = 2,
                Color = color,
                XValueType = ChartValueType.DateTime,
                IsXValueIndexed = false,
                IsVisibleInLegend = false
            };
        }

        private ContextMenuStrip CreateChartContextMenu(Chart chart)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Son 1 dakika", null, (_, _) => SelectChartWindow(60));
            menu.Items.Add("Son 5 dakika", null, (_, _) => SelectChartWindow(300));
            menu.Items.Add("Son 15 dakika", null, (_, _) => SelectChartWindow(900));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(
                "Grafiği PNG olarak dışa aktar",
                null,
                (_, _) => chartHistoryController.ExportPng(
                    this,
                    chart,
                    _ => footerStatusLabel.Text = "Grafik PNG olarak dışa aktarıldı."));
            return menu;
        }

        private void BuildWidgetOverlay()
        {
            widgetOverlayPanel = new AnimatedCardPanel
            {
                Dock = DockStyle.Fill,
                CornerRadius = 16,
                BorderWidth = 1,
                Visible = false
            };

            widgetTitleLabel = new Label
            {
                AutoSize = true,
                Font = UiFonts.TitleMd,
                Location = new Point(16, 14),
                Text = "Sistem Monitörü"
            };
            widgetRestoreButton = new ModernButton
            {
                Variant = ButtonVariant.Ghost,
                Glyph = VectorGlyphKind.Restore,
                CornerRadius = 6,
                Size = new Size(30, 26),
                Location = new Point(334, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "Normal moda dön"
            };
            widgetRestoreButton.Click += (_, _) => widgetController.SetWidgetMode(false);

            widgetCpuValueLabel = new Label
            {
                Font = UiFonts.MonoMd,
                Location = new Point(16, 52),
                Size = new Size(348, 30),
                Text = "CPU: -- °C  •  -- %"
            };
            widgetGpuValueLabel = new Label
            {
                Font = UiFonts.MonoMd,
                Location = new Point(16, 90),
                Size = new Size(348, 30),
                Text = "GPU: -- °C  •  -- %"
            };
            widgetRamValueLabel = new Label
            {
                Font = UiFonts.BodyMd,
                Location = new Point(16, 130),
                Size = new Size(348, 28),
                Text = "RAM: -- %"
            };

            widgetOverlayPanel.Controls.AddRange(new Control[]
            {
                widgetTitleLabel,
                widgetRestoreButton,
                widgetCpuValueLabel,
                widgetGpuValueLabel,
                widgetRamValueLabel
            });

            Controls.Add(widgetOverlayPanel);
            widgetOverlayPanel.BringToFront();
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            Rectangle workingArea = Screen.FromControl(this).WorkingArea;
            int targetWidth = Math.Min(1240, Math.Max(MinimumSize.Width, workingArea.Width - 24));
            int targetHeight = Math.Min(920, Math.Max(MinimumSize.Height, workingArea.Height - 24));
            Size = new Size(targetWidth, targetHeight);
            Location = new Point(
                workingArea.Left + Math.Max(0, (workingArea.Width - Width) / 2),
                workingArea.Top + Math.Max(0, (workingArea.Height - Height) / 2));

            ApplySelectedTheme();
            LayoutDashboard();
        }

        private void SelectChartWindow(double seconds)
        {
            activeChartWindowSeconds = seconds;
            chartHistoryController.SetWindow(seconds);

            window1MinButton.Variant = Math.Abs(seconds - 60) < 1 ? ButtonVariant.TabActive : ButtonVariant.TabInactive;
            window5MinButton.Variant = Math.Abs(seconds - 300) < 1 ? ButtonVariant.TabActive : ButtonVariant.TabInactive;
            window15MinButton.Variant = Math.Abs(seconds - 900) < 1 ? ButtonVariant.TabActive : ButtonVariant.TabInactive;

            ThemePalette palette = CurrentPalette;
            window1MinButton.ApplyPalette(palette, palette.SurfaceLow);
            window5MinButton.ApplyPalette(palette, palette.SurfaceLow);
            window15MinButton.ApplyPalette(palette, palette.SurfaceLow);
        }

        private void SwitchTab(bool chartsActive)
        {
            if (isChartsTabActive == chartsActive)
            {
                return;
            }

            isChartsTabActive = chartsActive;
            homeScrollPanel.Visible = !chartsActive;
            chartsScrollPanel.Visible = chartsActive;

            tabHomeButton.Variant = chartsActive ? ButtonVariant.TabInactive : ButtonVariant.TabActive;
            tabChartsButton.Variant = chartsActive ? ButtonVariant.TabActive : ButtonVariant.TabInactive;

            ThemePalette palette = CurrentPalette;
            tabHomeButton.ApplyPalette(palette, palette.SurfaceLow);
            tabChartsButton.ApplyPalette(palette, palette.SurfaceLow);

            LayoutDashboard();
        }

        private void LayoutDashboard()
        {
            if (!uiInitialized ||
                isLayingOut ||
                IsDisposed ||
                Disposing ||
                chromePanel is null ||
                footerPanel is null ||
                homeScrollPanel is null ||
                chartsScrollPanel is null ||
                ClientSize.Width <= 0 ||
                ClientSize.Height <= 0 ||
                widgetController is { IsWidgetMode: true })
            {
                return;
            }

            isLayingOut = true;
            SuspendLayout();
            try
            {
                LayoutHeaderBar();
                LayoutFooterBar();
                if (isChartsTabActive)
                {
                    LayoutChartsTab();
                }
                else
                {
                    LayoutHomeTab();
                }
            }
            finally
            {
                ResumeLayout(false);
                isLayingOut = false;
            }
        }

        private void LayoutHeaderBar()
        {
            int width = chromePanel.ClientSize.Width;
            int contentWidth = Math.Min(MaxContentWidth, Math.Max(320, width - PageHorizontalPadding * 2));
            int left = Math.Max(PageHorizontalPadding, (width - contentWidth) / 2);
            int rightEdge = left + contentWidth;

            // Window control buttons at top-right
            closeButton.Location = new Point(width - closeButton.Width - 10, 6);
            maximizeButton.Location = new Point(closeButton.Left - maximizeButton.Width - 2, 6);
            minimizeButton.Location = new Point(maximizeButton.Left - minimizeButton.Width - 2, 6);

            bool compactHeader = contentWidth < 980;
            int targetHeaderHeight = compactHeader ? 154 : 108;
            if (chromePanel.Height != targetHeaderHeight)
            {
                chromePanel.Height = targetHeaderHeight;
            }

            int topRowY = 34;
            headerIconBox.Location = new Point(left, topRowY + 2);

            int titleX = headerIconBox.Right + 14;
            headerTitleLabel.Location = new Point(titleX, topRowY);
            liveStatusBadge.ResizeToContent();
            liveStatusBadge.Location = new Point(
                headerTitleLabel.Right + 10,
                topRowY + (headerTitleLabel.Height - liveStatusBadge.Height) / 2);

            int rightClusterWidth = tabSegmentContainer.Width + 12 + toggleMonitorButton.Width + 8 + exportJsonButton.Width;
            int subtitleWidth = compactHeader
                ? Math.Max(180, contentWidth - (titleX - left))
                : Math.Max(180, rightEdge - rightClusterWidth - 16 - titleX);
            hardwareSubtitleLabel.Location = new Point(titleX, headerTitleLabel.Bottom + 3);
            hardwareSubtitleLabel.Size = new Size(subtitleWidth, 20);

            int clusterX = compactHeader ? left : rightEdge - rightClusterWidth;
            int clusterY = compactHeader ? headerIconBox.Bottom + 14 : topRowY + 3;

            tabSegmentContainer.Location = new Point(clusterX, clusterY);
            tabHomeButton.Location = new Point(5, 5);
            tabChartsButton.Location = new Point(tabHomeButton.Right + 4, 5);

            toggleMonitorButton.Location = new Point(tabSegmentContainer.Right + 12, clusterY + 2);
            exportJsonButton.Location = new Point(toggleMonitorButton.Right + 8, clusterY + 2);
        }

        private void LayoutFooterBar()
        {
            int width = footerPanel.ClientSize.Width;
            int contentWidth = Math.Min(MaxContentWidth, Math.Max(320, width - PageHorizontalPadding * 2));
            int left = Math.Max(PageHorizontalPadding, (width - contentWidth) / 2);

            int updatedWidth = 220;
            footerUpdatedLabel.Location = new Point(left + contentWidth - updatedWidth, 1);
            footerUpdatedLabel.Size = new Size(updatedWidth, footerPanel.ClientSize.Height - 2);

            footerStatusLabel.Location = new Point(left, 1);
            footerStatusLabel.Size = new Size(
                Math.Max(120, contentWidth - updatedWidth - 12),
                footerPanel.ClientSize.Height - 2);
        }

        private void LayoutHomeTab()
        {
            int availableWidth = Math.Max(320, homeScrollPanel.ClientSize.Width);
            int contentWidth = Math.Min(MaxContentWidth, Math.Max(320, availableWidth - PageHorizontalPadding * 2));
            int left = Math.Max(PageHorizontalPadding, (availableWidth - contentWidth) / 2);

            const int gap = 16;
            const int sectionGap = 22;
            int y = 20;

            // Section 1: 4 Gauge cards (4 cols >= 880, else 2x2)
            int gaugeColumns = contentWidth >= 880 ? 4 : 2;
            int gaugeCardWidth = (contentWidth - gap * (gaugeColumns - 1)) / gaugeColumns;
            const int gaugeCardHeight = 252;

            AnimatedCardPanel[] gaugeCards = { cpuTempCard, cpuUsageCard, gpuTempCard, gpuUsageCard };
            for (int i = 0; i < gaugeCards.Length; i++)
            {
                int col = i % gaugeColumns;
                int row = i / gaugeColumns;
                int cardX = col * (gaugeCardWidth + gap);
                int cardY = y + row * (gaugeCardHeight + gap);
                gaugeCards[i].Bounds = new Rectangle(cardX, cardY, gaugeCardWidth, gaugeCardHeight);
            }

            LayoutGaugeCardContents(cpuTempCard, cpuTempIcon, cpuTempTitle, cpuTempBadge, cpuTemperatureGauge, cpuTempDivider, cpuTempFooterLeft, cpuTempFooterRight);
            LayoutGaugeCardContents(cpuUsageCard, cpuUsageIcon, cpuUsageTitle, cpuUsageBadge, cpuUsageGauge, cpuUsageDivider, cpuUsageFooterLeft, cpuUsageFooterRight);
            LayoutGaugeCardContents(gpuTempCard, gpuTempIcon, gpuTempTitle, gpuTempBadge, gpuTemperatureGauge, gpuTempDivider, gpuTempFooterLeft, gpuTempFooterRight);
            LayoutGaugeCardContents(gpuUsageCard, gpuUsageIcon, gpuUsageTitle, gpuUsageBadge, gpuUsageGauge, gpuUsageDivider, gpuUsageFooterLeft, gpuUsageFooterRight);

            int gaugeRows = (gaugeCards.Length + gaugeColumns - 1) / gaugeColumns;
            y += gaugeRows * gaugeCardHeight + (gaugeRows - 1) * gap + sectionGap;

            // Section 2: RAM & Disk (2 cols >= 720, else stacked)
            int memColumns = contentWidth >= 720 ? 2 : 1;
            int memCardWidth = (contentWidth - gap * (memColumns - 1)) / memColumns;
            const int memCardHeight = 148;

            ramCard.Bounds = new Rectangle(0, y, memCardWidth, memCardHeight);
            diskCard.Bounds = memColumns == 2
                ? new Rectangle(memCardWidth + gap, y, memCardWidth, memCardHeight)
                : new Rectangle(0, y + memCardHeight + gap, memCardWidth, memCardHeight);

            LayoutMemoryCardContents(ramCard, ramIconBox, ramTitleLabel, ramSubtitleLabel, ramPercentLabel, ramProgressBar, ramStatusLabel, ramCapacityLabel);
            LayoutMemoryCardContents(diskCard, diskIconBox, diskTitleLabel, diskSubtitleLabel, diskHeadlineLabel, diskProgressBar, diskDetailLabel, diskStatusLabel);

            y += memColumns == 2 ? memCardHeight + sectionGap : memCardHeight * 2 + gap + sectionGap;

            // Section 3: CPU Cores
            const int coreCardHeight = 92;
            const int coreGridGap = 12;
            int coreColumns = contentWidth >= 880 ? 4 : 2;
            int innerWidth = Math.Max(200, contentWidth - 40);
            int coreCardWidth = (innerWidth - coreGridGap * (coreColumns - 1)) / coreColumns;

            int coreCount = coreCards.Count;
            int coreRows = coreCount == 0 ? 1 : (coreCount + coreColumns - 1) / coreColumns;
            int gridHeight = coreCount == 0 ? 64 : coreRows * coreCardHeight + Math.Max(0, coreRows - 1) * coreGridGap;

            int coresSectionHeight = 76 + gridHeight + 20;
            coresSectionCard.Bounds = new Rectangle(0, y, contentWidth, coresSectionHeight);

            coresTitleLabel.Location = new Point(20, 18);
            coresSubtitleLabel.Location = new Point(20, coresTitleLabel.Bottom + 2);

            coresUsageLegendLabel.Location = new Point(contentWidth - 20 - coresUsageLegendLabel.Width, 24);
            coresUsageDot.Location = new Point(coresUsageLegendLabel.Left - 16, 28);
            coresCriticalLegendLabel.Location = new Point(coresUsageDot.Left - 18 - coresCriticalLegendLabel.Width, 24);
            coresCriticalDot.Location = new Point(coresCriticalLegendLabel.Left - 16, 28);

            coresGridPanel.Bounds = new Rectangle(20, 72, innerWidth, gridHeight);
            if (coreCount == 0)
            {
                coresEmptyLabel.Visible = true;
                coresEmptyLabel.Bounds = new Rectangle(0, 0, innerWidth, gridHeight);
            }
            else
            {
                coresEmptyLabel.Visible = false;
                int index = 0;
                foreach (CoreCardWidgets widget in coreCards.Values)
                {
                    int col = index % coreColumns;
                    int row = index / coreColumns;
                    widget.Card.Bounds = new Rectangle(
                        col * (coreCardWidth + coreGridGap),
                        row * (coreCardHeight + coreGridGap),
                        coreCardWidth,
                        coreCardHeight);
                    widget.Layout();
                    index++;
                }
            }

            y += coresSectionHeight + sectionGap;

            // Section 4: Thresholds & Preferences
            int settingsColumns = contentWidth >= 900 ? 2 : 1;
            int settingsCardWidth = (contentWidth - gap * (settingsColumns - 1)) / settingsColumns;
            int thresholdHeight = contentWidth >= 560 ? 156 : 250;
            const int preferencesHeight = 192;
            int rowHeight = settingsColumns == 2 ? Math.Max(thresholdHeight, preferencesHeight) : thresholdHeight;

            thresholdCard.Bounds = new Rectangle(0, y, settingsCardWidth, rowHeight);
            preferencesCard.Bounds = settingsColumns == 2
                ? new Rectangle(settingsCardWidth + gap, y, settingsCardWidth, rowHeight)
                : new Rectangle(0, y + rowHeight + gap, settingsCardWidth, preferencesHeight);

            LayoutThresholdCard(thresholdCard);
            LayoutPreferencesCard(preferencesCard);

            y += (settingsColumns == 2 ? rowHeight : rowHeight + gap + preferencesHeight) + 24;

            homeContentContainer.Bounds = new Rectangle(
                left,
                homeScrollPanel.AutoScrollPosition.Y,
                contentWidth,
                y);
        }

        private static void LayoutGaugeCardContents(
            AnimatedCardPanel card,
            IconBadgeBox icon,
            Label title,
            StatusPillBadge badge,
            CircularProgressGauge gauge,
            Panel divider,
            Label footerLeft,
            Label footerRight)
        {
            int w = card.ClientSize.Width;
            badge.ResizeToContent();
            badge.Location = new Point(w - 18 - badge.Width, 18);

            icon.Location = new Point(18, 20);
            title.Location = new Point(icon.Right + 8, 20);
            title.Size = new Size(Math.Max(40, badge.Left - title.Left - 8), 22);

            int gaugeSize = 136;
            gauge.Bounds = new Rectangle((w - gaugeSize) / 2, 54, gaugeSize, gaugeSize);

            int dividerY = card.ClientSize.Height - 44;
            divider.Bounds = new Rectangle(18, dividerY, Math.Max(20, w - 36), 1);

            int footerY = dividerY + 11;
            footerRight.Size = new Size(64, 22);
            footerRight.Location = new Point(w - 18 - footerRight.Width, footerY);

            footerLeft.Location = new Point(18, footerY);
            footerLeft.Size = new Size(Math.Max(40, footerRight.Left - 24), 22);
        }

        private static void LayoutMemoryCardContents(
            AnimatedCardPanel card,
            IconBadgeBox iconBox,
            Label title,
            Label subtitle,
            Label headline,
            RoundedProgressBar progressBar,
            Label bottomLeft,
            Label bottomRight)
        {
            int w = card.ClientSize.Width;
            iconBox.Location = new Point(20, 20);
            title.Location = new Point(iconBox.Right + 12, 18);
            subtitle.Location = new Point(iconBox.Right + 12, title.Bottom + 2);

            headline.Size = new Size(136, 36);
            headline.Location = new Point(w - 20 - headline.Width, 20);

            progressBar.Bounds = new Rectangle(20, 82, Math.Max(40, w - 40), 10);

            bottomRight.Size = new Size(160, 22);
            bottomRight.Location = new Point(w - 20 - bottomRight.Width, 104);

            bottomLeft.Location = new Point(20, 104);
            bottomLeft.Size = new Size(Math.Max(60, bottomRight.Left - 28), 22);
        }

        private void LayoutThresholdCard(AnimatedCardPanel card)
        {
            int w = card.ClientSize.Width;
            thresholdTitleLabel.Location = new Point(20, 18);

            int innerWidth = Math.Max(180, w - 40);
            int cols = innerWidth >= 380 ? 3 : 1;
            const int gap = 12;
            int colWidth = (innerWidth - gap * (cols - 1)) / cols;
            int startY = 62;

            Label[] labels = { criticalInputLabel, refreshInputLabel, logInputLabel };
            RoundedInputBox[] boxes = { criticalInputBox, refreshInputBox, logInputBox };

            for (int i = 0; i < labels.Length; i++)
            {
                int col = cols == 1 ? 0 : i;
                int row = cols == 1 ? i : 0;
                int x = 20 + col * (colWidth + gap);
                int y = startY + row * 60;
                labels[i].Location = new Point(x, y);
                boxes[i].Bounds = new Rectangle(x, y + 22, colWidth, 38);
            }
        }

        private void LayoutPreferencesCard(AnimatedCardPanel card)
        {
            int w = card.ClientSize.Width;
            preferencesTitleLabel.Location = new Point(20, 18);

            int innerWidth = Math.Max(200, w - 40);
            const int gap = 12;
            int colWidth = (innerWidth - gap) / 2;
            const int tileHeight = 48;
            int startY = 62;

            PreferenceTile[] tiles = { loggingTile, temperatureColorsTile, startWithWindowsTile, darkThemeTile };
            for (int i = 0; i < tiles.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                tiles[i].Container.Bounds = new Rectangle(
                    20 + col * (colWidth + gap),
                    startY + row * (tileHeight + gap),
                    colWidth,
                    tileHeight);
                tiles[i].Layout();
            }
        }

        private void LayoutChartsTab()
        {
            int availableWidth = Math.Max(320, chartsScrollPanel.ClientSize.Width);
            int contentWidth = Math.Min(MaxContentWidth, Math.Max(320, availableWidth - PageHorizontalPadding * 2));
            int left = Math.Max(PageHorizontalPadding, (availableWidth - contentWidth) / 2);

            int y = 20;
            chartsSectionTitleLabel.Location = new Point(0, y + 6);
            chartWindowSegment.Location = new Point(contentWidth - chartWindowSegment.Width, y);
            window1MinButton.Location = new Point(4, 4);
            window5MinButton.Location = new Point(window1MinButton.Right + 2, 4);
            window15MinButton.Location = new Point(window5MinButton.Right + 2, 4);

            y += 54;

            const int gap = 16;
            int columns = contentWidth >= 900 ? 2 : 1;
            int cardWidth = (contentWidth - gap * (columns - 1)) / columns;
            int cardHeight = Math.Max(320, Math.Min(420, chartsScrollPanel.ClientSize.Height - 108));

            tempChartCard.Bounds = new Rectangle(0, y, cardWidth, cardHeight);
            usageChartCard.Bounds = columns == 2
                ? new Rectangle(cardWidth + gap, y, cardWidth, cardHeight)
                : new Rectangle(0, y + cardHeight + gap, cardWidth, cardHeight);

            LayoutChartCardContents(
                tempChartCard,
                tempChartTitleLabel,
                tempChartReadoutLabel,
                tempChartExportButton,
                tempChartCpuDot,
                tempChartCpuLegend,
                tempChartGpuDot,
                tempChartGpuLegend,
                temperatureHistoryChart);

            LayoutChartCardContents(
                usageChartCard,
                usageChartTitleLabel,
                usageChartReadoutLabel,
                usageChartExportButton,
                usageChartCpuDot,
                usageChartCpuLegend,
                usageChartGpuDot,
                usageChartGpuLegend,
                usageHistoryChart);

            int totalHeight = y + (columns == 2 ? cardHeight : cardHeight * 2 + gap) + 24;
            chartsContentContainer.Bounds = new Rectangle(
                left,
                chartsScrollPanel.AutoScrollPosition.Y,
                contentWidth,
                totalHeight);
        }

        private static void LayoutChartCardContents(
            AnimatedCardPanel card,
            Label title,
            Label readout,
            ModernButton exportBtn,
            Panel dot1,
            Label legend1,
            Panel dot2,
            Label legend2,
            Chart chart)
        {
            int w = card.ClientSize.Width;
            int h = card.ClientSize.Height;

            exportBtn.Location = new Point(w - 18 - exportBtn.Width, 16);
            readout.Size = new Size(138, 26);
            readout.Location = new Point(exportBtn.Left - readout.Width - 8, 17);

            title.Location = new Point(20, 17);
            title.Size = new Size(Math.Max(80, readout.Left - 28), 28);

            dot1.Location = new Point(20, 52);
            legend1.Location = new Point(dot1.Right + 6, 48);
            dot2.Location = new Point(legend1.Right + 16, 52);
            legend2.Location = new Point(dot2.Right + 6, 48);

            chart.Bounds = new Rectangle(14, 76, Math.Max(60, w - 28), Math.Max(120, h - 92));
        }

        private void ApplySelectedTheme()
        {
            ThemeMode mode = CurrentThemeMode;
            ThemePalette palette = ThemePalette.Get(mode);

            BackColor = palette.Surface;
            ForeColor = palette.OnSurface;

            chromePanel.BackColor = palette.Surface;
            headerDivider.BackColor = palette.OutlineVariant;
            headerTitleLabel.ForeColor = palette.OnSurface;
            hardwareSubtitleLabel.ForeColor = palette.OnSurfaceVariant;

            minimizeButton.ApplyPalette(palette, palette.Surface);
            maximizeButton.ApplyPalette(palette, palette.Surface);
            closeButton.ApplyPalette(palette, palette.Surface);

            headerIconBox.ParentSurfaceColor = palette.Surface;
            headerIconBox.FillColor = palette.SurfaceHigh;
            headerIconBox.BorderColor = palette.OutlineVariant;
            headerIconBox.GlyphColor = palette.Primary;

            tabSegmentContainer.ParentSurfaceColor = palette.Surface;
            tabSegmentContainer.NormalBackColor = palette.SurfaceLow;
            tabSegmentContainer.BackColor = palette.SurfaceLow;
            tabSegmentContainer.DefaultBorderColor = palette.OutlineVariant;
            tabSegmentContainer.BorderColor = palette.OutlineVariant;

            tabHomeButton.ApplyPalette(palette, palette.SurfaceLow);
            tabChartsButton.ApplyPalette(palette, palette.SurfaceLow);
            toggleMonitorButton.ApplyPalette(palette, palette.Surface);
            exportJsonButton.ApplyPalette(palette, palette.Surface);

            contentHostPanel.BackColor = palette.Surface;
            homeScrollPanel.BackColor = palette.Surface;
            homeContentContainer.BackColor = palette.Surface;
            chartsScrollPanel.BackColor = palette.Surface;
            chartsContentContainer.BackColor = palette.Surface;

            footerPanel.BackColor = palette.Surface;
            footerDivider.BackColor = palette.OutlineVariant;
            footerStatusLabel.ForeColor = palette.OnSurfaceVariant;
            footerUpdatedLabel.ForeColor = palette.OnSurfaceVariant;

            // Gauge cards
            StyleGaugeCardTheme(cpuTempCard, cpuTempIcon, cpuTempTitle, cpuTemperatureGauge, cpuTempDivider, cpuTempFooterLeft, palette);
            StyleGaugeCardTheme(cpuUsageCard, cpuUsageIcon, cpuUsageTitle, cpuUsageGauge, cpuUsageDivider, cpuUsageFooterLeft, palette);
            StyleGaugeCardTheme(gpuTempCard, gpuTempIcon, gpuTempTitle, gpuTemperatureGauge, gpuTempDivider, gpuTempFooterLeft, palette);
            StyleGaugeCardTheme(gpuUsageCard, gpuUsageIcon, gpuUsageTitle, gpuUsageGauge, gpuUsageDivider, gpuUsageFooterLeft, palette);

            // RAM & Disk
            StyleSurfaceLowCard(ramCard, palette);
            ramIconBox.ParentSurfaceColor = palette.SurfaceLow;
            ramIconBox.FillColor = palette.SurfaceHigh;
            ramIconBox.GlyphColor = palette.Primary;
            ramTitleLabel.ForeColor = palette.OnSurface;
            ramSubtitleLabel.ForeColor = palette.OnSurfaceVariant;
            ramPercentLabel.ForeColor = palette.OnSurface;
            ramProgressBar.ParentSurfaceColor = palette.SurfaceLow;
            ramProgressBar.TrackColor = palette.SurfaceHighest;
            ramCapacityLabel.ForeColor = palette.OnSurfaceVariant;

            StyleSurfaceLowCard(diskCard, palette);
            diskIconBox.ParentSurfaceColor = palette.SurfaceLow;
            diskIconBox.FillColor = palette.SurfaceHigh;
            diskIconBox.GlyphColor = palette.Primary;
            diskTitleLabel.ForeColor = palette.OnSurface;
            diskSubtitleLabel.ForeColor = palette.OnSurfaceVariant;
            diskHeadlineLabel.ForeColor = palette.OnSurface;
            diskProgressBar.ParentSurfaceColor = palette.SurfaceLow;
            diskProgressBar.TrackColor = palette.SurfaceHighest;
            diskDetailLabel.ForeColor = palette.OnSurfaceVariant;

            // Cores section
            StyleSurfaceLowCard(coresSectionCard, palette);
            coresTitleLabel.ForeColor = palette.OnSurface;
            coresSubtitleLabel.ForeColor = palette.OnSurfaceVariant;
            coresCriticalDot.BackColor = palette.Critical;
            coresCriticalLegendLabel.ForeColor = palette.OnSurfaceVariant;
            coresUsageDot.BackColor = palette.Primary;
            coresUsageLegendLabel.ForeColor = palette.OnSurfaceVariant;
            coresGridPanel.BackColor = palette.SurfaceLow;
            coresEmptyLabel.ForeColor = palette.OnSurfaceVariant;

            foreach (CoreCardWidgets widget in coreCards.Values)
            {
                widget.ApplyPalette(palette);
            }

            // Thresholds & Preferences
            StyleSurfaceLowCard(thresholdCard, palette);
            thresholdTitleLabel.ForeColor = palette.OnSurface;
            criticalInputLabel.ForeColor = palette.OnSurfaceVariant;
            refreshInputLabel.ForeColor = palette.OnSurfaceVariant;
            logInputLabel.ForeColor = palette.OnSurfaceVariant;
            criticalInputBox.ApplyPalette(palette, palette.SurfaceLow);
            refreshInputBox.ApplyPalette(palette, palette.SurfaceLow);
            logInputBox.ApplyPalette(palette, palette.SurfaceLow);

            StyleSurfaceLowCard(preferencesCard, palette);
            preferencesTitleLabel.ForeColor = palette.OnSurface;
            loggingTile.ApplyPalette(palette);
            temperatureColorsTile.ApplyPalette(palette);
            startWithWindowsTile.ApplyPalette(palette);
            darkThemeTile.ApplyPalette(palette);

            // Charts tab
            chartsSectionTitleLabel.ForeColor = palette.OnSurface;
            chartWindowSegment.ParentSurfaceColor = palette.Surface;
            chartWindowSegment.NormalBackColor = palette.SurfaceLow;
            chartWindowSegment.BackColor = palette.SurfaceLow;
            chartWindowSegment.DefaultBorderColor = palette.OutlineVariant;
            chartWindowSegment.BorderColor = palette.OutlineVariant;
            window1MinButton.ApplyPalette(palette, palette.SurfaceLow);
            window5MinButton.ApplyPalette(palette, palette.SurfaceLow);
            window15MinButton.ApplyPalette(palette, palette.SurfaceLow);

            StyleSurfaceLowCard(tempChartCard, palette);
            tempChartTitleLabel.ForeColor = palette.OnSurface;
            tempChartReadoutLabel.ForeColor = palette.Critical;
            tempChartExportButton.ApplyPalette(palette, palette.SurfaceLow);
            tempChartCpuDot.BackColor = palette.Critical;
            tempChartCpuLegend.ForeColor = palette.OnSurfaceVariant;
            tempChartGpuDot.BackColor = palette.Warning;
            tempChartGpuLegend.ForeColor = palette.OnSurfaceVariant;
            ThemeManager.ApplyChartPalette(temperatureHistoryChart, palette);

            StyleSurfaceLowCard(usageChartCard, palette);
            usageChartTitleLabel.ForeColor = palette.OnSurface;
            usageChartReadoutLabel.ForeColor = palette.Primary;
            usageChartExportButton.ApplyPalette(palette, palette.SurfaceLow);
            usageChartCpuDot.BackColor = palette.Primary;
            usageChartCpuLegend.ForeColor = palette.OnSurfaceVariant;
            usageChartGpuDot.BackColor = palette.Success;
            usageChartGpuLegend.ForeColor = palette.OnSurfaceVariant;
            ThemeManager.ApplyChartPalette(usageHistoryChart, palette);
            if (usageHistoryChart.Series.Count >= 2)
            {
                usageHistoryChart.Series[0].Color = palette.Primary;
                usageHistoryChart.Series[1].Color = palette.Success;
            }

            // Widget overlay
            StyleSurfaceLowCard(widgetOverlayPanel, palette);
            widgetOverlayPanel.ParentSurfaceColor = palette.Surface;
            widgetTitleLabel.ForeColor = palette.OnSurface;
            widgetRestoreButton.ApplyPalette(palette, palette.SurfaceLow);
            widgetCpuValueLabel.ForeColor = palette.OnSurface;
            widgetGpuValueLabel.ForeColor = palette.OnSurface;
            widgetRamValueLabel.ForeColor = palette.OnSurfaceVariant;

            UpdateMonitoringStatusVisuals();

            if (lastMetrics is not null)
            {
                RefreshMetricsVisuals(lastMetrics);
            }
            else
            {
                ApplyIdleGaugeVisuals(palette);
            }

            Invalidate();
        }

        private static void StyleSurfaceLowCard(AnimatedCardPanel card, ThemePalette palette)
        {
            card.ParentSurfaceColor = palette.Surface;
            card.NormalBackColor = palette.SurfaceLow;
            card.HoverBackColor = palette.SurfaceHigh;
            card.DefaultBorderColor = palette.OutlineVariant;
            card.PulseBorderColor = palette.Critical;
            card.PulseFillColor = ThemePalette.Blend(palette.Critical, palette.SurfaceLow, 0.14F);
            if (!card.PulseEnabled)
            {
                card.BackColor = palette.SurfaceLow;
                card.BorderColor = palette.OutlineVariant;
            }

            card.Invalidate();
        }

        private void StyleGaugeCardTheme(
            AnimatedCardPanel card,
            IconBadgeBox icon,
            Label title,
            CircularProgressGauge gauge,
            Panel divider,
            Label footerLeft,
            ThemePalette palette)
        {
            StyleSurfaceLowCard(card, palette);
            icon.ParentSurfaceColor = palette.SurfaceLow;
            icon.FillColor = palette.SurfaceLow;
            title.ForeColor = palette.OnSurface;
            gauge.BackColor = palette.SurfaceLow;
            gauge.ForeColor = palette.OnSurface;
            gauge.SubTextColor = palette.OnSurfaceVariant;
            gauge.TrackColor = palette.SurfaceHighest;
            divider.BackColor = palette.OutlineVariant;
            footerLeft.ForeColor = palette.OnSurfaceVariant;
        }

        private void ApplyIdleGaugeVisuals(ThemePalette palette)
        {
            cpuTempIcon.GlyphColor = palette.Primary;
            cpuUsageIcon.GlyphColor = palette.Primary;
            gpuTempIcon.GlyphColor = palette.Primary;
            gpuUsageIcon.GlyphColor = palette.Primary;

            cpuTempBadge.ApplyStatus("Hazır", palette.OnSurfaceVariant, palette.SurfaceLow);
            cpuUsageBadge.ApplyStatus("Hazır", palette.OnSurfaceVariant, palette.SurfaceLow);
            gpuTempBadge.ApplyStatus("Hazır", palette.OnSurfaceVariant, palette.SurfaceLow);
            gpuUsageBadge.ApplyStatus("Hazır", palette.OnSurfaceVariant, palette.SurfaceLow);

            cpuTempFooterRight.ForeColor = palette.OnSurfaceVariant;
            cpuUsageFooterRight.ForeColor = palette.OnSurface;
            gpuTempFooterRight.ForeColor = palette.OnSurfaceVariant;
            gpuUsageFooterRight.ForeColor = palette.OnSurface;

            ramProgressBar.FillColor = palette.Primary;
            ramStatusLabel.ForeColor = palette.OnSurfaceVariant;
            diskProgressBar.FillColor = palette.Primary;
            diskStatusLabel.ForeColor = palette.Success;
        }

        private void UpdateMonitoringStatusVisuals()
        {
            ThemePalette palette = CurrentPalette;
            bool running = monitoringCoordinator.IsRunning;

            if (running)
            {
                liveStatusBadge.ApplyStatus("Canlı İzleme", palette.Success, palette.Surface, withDot: true);
                toggleMonitorButton.Glyph = VectorGlyphKind.PauseCircle;
                toggleMonitorButton.Text = "Durdur";
            }
            else
            {
                liveStatusBadge.ApplyStatus("Duraklatıldı", palette.OnSurfaceVariant, palette.Surface, withDot: true);
                toggleMonitorButton.Glyph = VectorGlyphKind.PlayCircle;
                toggleMonitorButton.Text = "Başlat";
            }

            LayoutHeaderBar();
        }

        private void UpdateThresholdTexts()
        {
            float threshold = (float)criticalTemperatureNumericUpDown.Value;
            string thresholdText = $"Eşik: {threshold.ToString("0", TurkishCulture)}°C";
            cpuTemperatureGauge.CriticalThreshold = threshold;
            cpuTemperatureGauge.SubText = thresholdText;
            gpuTemperatureGauge.CriticalThreshold = threshold;
            gpuTemperatureGauge.SubText = thresholdText;

            coresCriticalLegendLabel.Text = $"Kritik (≥ {threshold.ToString("0", TurkishCulture)}°C)";

            if (temperatureHistoryChart.ChartAreas.FindByName("History") is ChartArea area &&
                area.AxisY.StripLines.Count > 0)
            {
                area.AxisY.StripLines[0].IntervalOffset = threshold;
            }
        }

        private void pulseTimer_Tick(object? sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            pulseVisible = !pulseVisible;
            cpuTempCard.SetPulse(cpuTemperatureCritical, pulseVisible);
            gpuTempCard.SetPulse(gpuTemperatureCritical, pulseVisible);
        }

        private void toggleButton_Click(object? sender, EventArgs e)
        {
            if (monitoringCoordinator.IsRunning)
            {
                monitoringCoordinator.Stop();
                footerStatusLabel.Text = "Ölçüm durduruldu.";
                UpdateMonitoringStatusVisuals();
                return;
            }

            monitoringCoordinator.Start();
            footerStatusLabel.Text = $"Tüm sensörler etkin • Yenileme aralığı: {intervalNumericUpDown.Value.ToString("F1", TurkishCulture)} sn";
            UpdateMonitoringStatusVisuals();
        }

        private void intervalNumericUpDown_ValueChanged(object? sender, EventArgs e)
        {
            if (monitoringCoordinator is null)
            {
                return;
            }

            if (!monitoringCoordinator.SetInterval(intervalNumericUpDown.Value))
            {
                intervalNumericUpDown.Value = 1.0M;
                footerStatusLabel.Text = "Yenileme sıklığı 0,1–60 saniye arasında olmalıdır.";
                return;
            }

            if (monitoringCoordinator.IsRunning)
            {
                footerStatusLabel.Text = $"Tüm sensörler etkin • Yenileme aralığı: {intervalNumericUpDown.Value.ToString("F1", TurkishCulture)} sn";
            }
        }

        private void criticalTemperatureNumericUpDown_ValueChanged(object? sender, EventArgs e)
        {
            UpdateThresholdTexts();
            if (lastMetrics is not null)
            {
                RefreshMetricsVisuals(lastMetrics);
            }
            LayoutHomeTab();
        }

        private void HandleMonitoringError(Exception exception)
        {
            AppLogger.Error("Donanım okuması başarısız.", exception);
            InvokeOnUi(() =>
            {
                cpuTemperatureGauge.Value = null;
                cpuUsageGauge.Value = null;
                gpuTemperatureGauge.Value = null;
                gpuUsageGauge.Value = null;
                cpuTemperatureCritical = false;
                gpuTemperatureCritical = false;
                cpuTempCard.SetPulse(false, false);
                gpuTempCard.SetPulse(false, false);
                ApplyIdleGaugeVisuals(CurrentPalette);
                footerStatusLabel.Text = $"Sıcaklık okunamadı: {exception.Message}";
            });
        }

        private void ApplyMetricsToUi(HardwareMetrics metrics)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            if (metrics.CpuTemperature is float rawTemperature)
            {
                float smoothedTemperature = cpuTemperatureAverage.Add(rawTemperature);
                metrics = metrics with { CpuTemperature = smoothedTemperature };
            }
            else
            {
                cpuTemperatureAverage.Clear();
            }

            lastMetrics = metrics;

            footerUpdatedLabel.Text = $"Son güncelleme: {DateTime.Now:T}";
            if (metrics.CpuTemperature is float value)
            {
                footerStatusLabel.Text = $"Tüm sensörler etkin • Yenileme aralığı: {intervalNumericUpDown.Value.ToString("F1", TurkishCulture)} sn";
                if (appSettings.SafetyEnabled)
                {
                    try
                    {
                        safetyMonitor.Observe(value);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.Error("Güvenlik eylemi gerçekleştirilemedi.", ex);
                        footerStatusLabel.Text = $"Güvenlik eylemi gerçekleştirilemedi: {ex.Message}";
                    }
                }
            }
            else
            {
                footerStatusLabel.Text = "Bu bilgisayarda CPU sıcaklık sensörü bulunamadı.";
            }

            RefreshMetricsVisuals(metrics);
            chartHistoryController.Update(metrics);
            LogMetricsIfDue(metrics);
        }

        private void RefreshMetricsVisuals(HardwareMetrics metrics)
        {
            ThemePalette palette = CurrentPalette;
            float threshold = (float)criticalTemperatureNumericUpDown.Value;
            bool useTempColors = temperatureColorsTile.Toggle.Checked;

            if (!string.IsNullOrWhiteSpace(metrics.CpuName))
            {
                detectedCpuName = metrics.CpuName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(metrics.GpuName))
            {
                detectedGpuName = metrics.GpuName.Trim();
            }

            hardwareSubtitleLabel.Text = $"{detectedCpuName} • {detectedGpuName}";

            // CPU Temperature Card
            cpuTemperatureGauge.UseTemperatureColors = useTempColors;
            cpuTemperatureGauge.CriticalThreshold = threshold;
            cpuTemperatureGauge.AccentColor = useTempColors ? null : palette.Primary;
            cpuTemperatureGauge.Value = metrics.CpuTemperature;
            cpuTempFooterLeft.Text = ShortenHardwareName(detectedCpuName);
            ApplyTemperatureCardStatus(
                metrics.CpuTemperature,
                threshold,
                useTempColors,
                palette,
                cpuTempIcon,
                cpuTempBadge,
                cpuTempFooterRight,
                out cpuTemperatureCritical);
            cpuTempCard.SetPulse(cpuTemperatureCritical, pulseVisible);

            // CPU Usage Card
            cpuUsageGauge.Value = metrics.CpuUsage;
            cpuUsageGauge.AccentColor = GetUsageColor(metrics.CpuUsage, palette);
            cpuUsageFooterLeft.Text = metrics.Cores.Count > 0 ? $"{metrics.Cores.Count} Çekirdek" : "CPU Yükü";
            cpuUsageFooterRight.Text = FormatPercentage(metrics.CpuUsage);
            cpuUsageFooterRight.ForeColor = palette.OnSurface;
            ApplyUsageCardStatus(metrics.CpuUsage, palette, cpuUsageIcon, cpuUsageBadge);

            // GPU Temperature Card
            gpuTemperatureGauge.UseTemperatureColors = useTempColors;
            gpuTemperatureGauge.CriticalThreshold = threshold;
            gpuTemperatureGauge.AccentColor = useTempColors ? null : palette.Primary;
            gpuTemperatureGauge.Value = metrics.GpuTemperature;
            gpuTempFooterLeft.Text = ShortenHardwareName(detectedGpuName);
            ApplyTemperatureCardStatus(
                metrics.GpuTemperature,
                threshold,
                useTempColors,
                palette,
                gpuTempIcon,
                gpuTempBadge,
                gpuTempFooterRight,
                out gpuTemperatureCritical);
            gpuTempCard.SetPulse(gpuTemperatureCritical, pulseVisible);

            // GPU Usage Card
            gpuUsageGauge.Value = metrics.GpuUsage;
            gpuUsageGauge.AccentColor = GetUsageColor(metrics.GpuUsage, palette);
            gpuUsageFooterLeft.Text = "GPU Çekirdeği";
            gpuUsageFooterRight.Text = FormatPercentage(metrics.GpuUsage);
            gpuUsageFooterRight.ForeColor = palette.OnSurface;
            ApplyUsageCardStatus(metrics.GpuUsage, palette, gpuUsageIcon, gpuUsageBadge);

            // RAM Card
            UpdateMemoryCard(metrics, palette);

            // Disk Card
            UpdateDiskCard(metrics, palette);

            // Cores Grid
            UpdateCoreCards(metrics.Cores, threshold, useTempColors, palette);

            // Charts Tab live readouts
            tempChartReadoutLabel.Text = $"{FormatTemperature(metrics.CpuTemperature)} / {FormatTemperature(metrics.GpuTemperature)}";
            usageChartReadoutLabel.Text = $"{FormatPercentage(metrics.CpuUsage)} / {FormatPercentage(metrics.GpuUsage)}";

            // Compact Floating Widget values
            widgetCpuValueLabel.Text = $"CPU: {FormatTemperature(metrics.CpuTemperature)}  •  {FormatPercentage(metrics.CpuUsage)}";
            widgetGpuValueLabel.Text = $"GPU: {FormatTemperature(metrics.GpuTemperature)}  •  {FormatPercentage(metrics.GpuUsage)}";
            widgetRamValueLabel.Text = $"RAM: {FormatPercentage(metrics.MemoryUsage)}";
        }

        private static void ApplyTemperatureCardStatus(
            float? temperature,
            float threshold,
            bool useTempColors,
            ThemePalette palette,
            IconBadgeBox icon,
            StatusPillBadge badge,
            Label footerRight,
            out bool isCritical)
        {
            if (temperature is not float temp)
            {
                isCritical = false;
                icon.GlyphColor = palette.OnSurfaceVariant;
                badge.ApplyStatus("Sensör Yok", palette.OnSurfaceVariant, palette.SurfaceLow);
                footerRight.Text = "--";
                footerRight.ForeColor = palette.OnSurfaceVariant;
                return;
            }

            if (temp >= threshold)
            {
                isCritical = true;
                Color semantic = useTempColors ? palette.Critical : palette.Primary;
                icon.GlyphColor = semantic;
                badge.ApplyStatus("Kritik", semantic, palette.SurfaceLow);
                float delta = temp - threshold;
                footerRight.Text = $"+{delta.ToString("0.0", TurkishCulture)}°C";
                footerRight.ForeColor = semantic;
                return;
            }

            isCritical = false;
            if (temp >= 65F)
            {
                Color semantic = useTempColors ? palette.Warning : palette.Primary;
                icon.GlyphColor = semantic;
                badge.ApplyStatus("Yüksek", semantic, palette.SurfaceLow);
                footerRight.Text = "Ilık";
                footerRight.ForeColor = semantic;
                return;
            }

            Color normalColor = useTempColors ? palette.Success : palette.Primary;
            icon.GlyphColor = normalColor;
            badge.ApplyStatus("Normal", normalColor, palette.SurfaceLow);
            footerRight.Text = "Serin";
            footerRight.ForeColor = normalColor;
        }

        private static void ApplyUsageCardStatus(
            float? usage,
            ThemePalette palette,
            IconBadgeBox icon,
            StatusPillBadge badge)
        {
            if (usage is not float value)
            {
                icon.GlyphColor = palette.Primary;
                badge.ApplyStatus("Sensör Yok", palette.OnSurfaceVariant, palette.SurfaceLow);
                return;
            }

            if (value >= 90F)
            {
                icon.GlyphColor = palette.Critical;
                badge.ApplyStatus("Kritik", palette.Critical, palette.SurfaceLow);
            }
            else if (value >= 70F)
            {
                icon.GlyphColor = palette.Warning;
                badge.ApplyStatus("Yüksek", palette.Warning, palette.SurfaceLow);
            }
            else
            {
                icon.GlyphColor = palette.Primary;
                badge.ApplyStatus("Normal", palette.Success, palette.SurfaceLow);
            }
        }

        private static Color GetUsageColor(float? usage, ThemePalette palette)
        {
            if (usage is not float value)
            {
                return palette.Primary;
            }

            if (value >= 90F)
            {
                return palette.Critical;
            }

            return value >= 70F ? palette.Warning : palette.Primary;
        }

        private void UpdateMemoryCard(HardwareMetrics metrics, ThemePalette palette)
        {
            float? usage = metrics.MemoryUsage;
            ramPercentLabel.Text = FormatPercentage(usage);
            ramProgressBar.Value = usage ?? 0F;

            Color barColor;
            string statusText;
            if (usage is not float pct)
            {
                barColor = palette.Primary;
                statusText = "Bellek verisi okunamıyor";
            }
            else if (pct >= 90F)
            {
                barColor = palette.Critical;
                statusText = "Kritik bellek kullanımı";
            }
            else if (pct >= 75F)
            {
                barColor = palette.Warning;
                statusText = "Yüksek bellek kullanımı";
            }
            else
            {
                barColor = palette.Success;
                statusText = "Normal bellek kullanımı";
            }

            ramIconBox.GlyphColor = barColor;
            ramProgressBar.FillColor = barColor;
            ramStatusLabel.Text = statusText;
            ramStatusLabel.ForeColor = usage.HasValue ? barColor : palette.OnSurfaceVariant;

            if (metrics.MemoryUsedGb is float used && metrics.MemoryTotalGb is float total)
            {
                ramCapacityLabel.Text = $"{used.ToString("0.0", TurkishCulture)} GB / {total.ToString("0.0", TurkishCulture)} GB";
            }
            else
            {
                ramCapacityLabel.Text = "-- / -- GB";
            }
        }

        private void UpdateDiskCard(HardwareMetrics metrics, ThemePalette palette)
        {
            if (metrics.DiskUsedBytes is long usedBytes && metrics.DiskTotalBytes is long totalBytes && totalBytes > 0)
            {
                float usedPct = Math.Clamp((float)(usedBytes * 100D / totalBytes), 0F, 100F);
                diskHeadlineLabel.Text = FormatByteSize(usedBytes);
                diskProgressBar.Value = usedPct;

                string root = Path.GetPathRoot(Environment.SystemDirectory) ?? "Sistem";
                string ioText = (metrics.DiskRead.HasValue || metrics.DiskWrite.HasValue)
                    ? $" • Okuma: {FormatRate(metrics.DiskRead)} / Yazma: {FormatRate(metrics.DiskWrite)}"
                    : string.Empty;
                diskDetailLabel.Text = $"{root.TrimEnd('\\')} • {FormatByteSize(usedBytes)} / {FormatByteSize(totalBytes)}{ioText}";

                if (usedPct >= 92F)
                {
                    diskProgressBar.FillColor = palette.Critical;
                    diskStatusLabel.Text = "Kritik doluluk";
                    diskStatusLabel.ForeColor = palette.Critical;
                }
                else if (usedPct >= 80F)
                {
                    diskProgressBar.FillColor = palette.Warning;
                    diskStatusLabel.Text = "Doluluk yüksek";
                    diskStatusLabel.ForeColor = palette.Warning;
                }
                else
                {
                    diskProgressBar.FillColor = palette.Primary;
                    diskStatusLabel.Text = "Sağlıklı";
                    diskStatusLabel.ForeColor = palette.Success;
                }
            }
            else
            {
                diskHeadlineLabel.Text = "-- GB";
                diskProgressBar.Value = 0F;
                diskProgressBar.FillColor = palette.Primary;
                diskDetailLabel.Text = $"Okuma: {FormatRate(metrics.DiskRead)} / Yazma: {FormatRate(metrics.DiskWrite)}";
                diskStatusLabel.Text = "Sağlıklı";
                diskStatusLabel.ForeColor = palette.Success;
            }
        }

        private void UpdateCoreCards(
            IReadOnlyList<CoreMetric> cores,
            float threshold,
            bool useTempColors,
            ThemePalette palette)
        {
            bool countChanged = cores.Count != coreCards.Count;
            if (countChanged && cores.Count > 0)
            {
                coresGridPanel.SuspendLayout();
                foreach (CoreCardWidgets existing in coreCards.Values)
                {
                    coresGridPanel.Controls.Remove(existing.Card);
                    existing.Card.Dispose();
                }

                coreCards.Clear();
                foreach (CoreMetric core in cores)
                {
                    var widget = new CoreCardWidgets(core.Name, palette);
                    coreCards.Add(core.Name, widget);
                    coresGridPanel.Controls.Add(widget.Card);
                }

                coresGridPanel.ResumeLayout(false);
                coresSubtitleLabel.Text = $"{cores.Count} mantıksal çekirdeğin anlık sıcaklık ve yük dağılımı";
                LayoutHomeTab();
            }

            foreach (CoreMetric core in cores)
            {
                if (!coreCards.TryGetValue(core.Name, out CoreCardWidgets? widget))
                {
                    continue;
                }

                widget.Update(core, threshold, useTempColors, palette);
            }
        }

        private void LogMetricsIfDue(HardwareMetrics metrics)
        {
            if (!loggingTile.Toggle.Checked)
            {
                lastLogUtc = null;
                return;
            }

            TimeSpan interval = TimeSpan.FromSeconds((double)logIntervalNumericUpDown.Value);
            DateTime now = DateTime.UtcNow;

            if (lastLogUtc.HasValue && now - lastLogUtc.Value < interval)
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
                footerStatusLabel.Text = "Loglar JSON olarak dışa aktarıldı.";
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

        private void useTemperatureColorsCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
        }

        private void startWithWindowsCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
        }

        private void darkThemeCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
        }

        private void useTemperatureColorsToggle_CheckedChanged(object? sender, EventArgs e)
        {
            if (suppressSettingEvents)
            {
                return;
            }

            if (lastMetrics is not null)
            {
                RefreshMetricsVisuals(lastMetrics);
            }
        }

        private void darkThemeToggle_CheckedChanged(object? sender, EventArgs e)
        {
            if (suppressSettingEvents)
            {
                return;
            }

            ApplySelectedTheme();
        }

        private void startWithWindowsToggle_CheckedChanged(object? sender, EventArgs e)
        {
            if (suppressSettingEvents)
            {
                return;
            }

            try
            {
                using RegistryKey? runKey = Registry.CurrentUser.CreateSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run");

                if (runKey is null)
                {
                    throw new InvalidOperationException("Windows başlangıç kayıt anahtarı açılamadı.");
                }

                if (startWithWindowsTile.Toggle.Checked)
                {
                    string executablePath = Environment.ProcessPath ?? Application.ExecutablePath;
                    runKey.SetValue("CpuMonitor", $"\"{executablePath}\"");
                }
                else
                {
                    runKey.DeleteValue("CpuMonitor", throwOnMissingValue: false);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                AppLogger.Error("Windows başlangıç ayarı değiştirilemedi.", ex);
                startWithWindowsTile.Toggle.CheckedChanged -= startWithWindowsToggle_CheckedChanged;
                startWithWindowsTile.Toggle.Checked = !startWithWindowsTile.Toggle.Checked;
                startWithWindowsTile.Toggle.CheckedChanged += startWithWindowsToggle_CheckedChanged;
                MessageBox.Show(
                    this,
                    $"Windows başlangıç ayarı değiştirilemedi:\n{ex.Message}",
                    "Ayar hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void SetWidgetModeLayout(bool widgetMode)
        {
            chromePanel.Visible = !widgetMode;
            contentHostPanel.Visible = !widgetMode;
            footerPanel.Visible = !widgetMode;
            widgetOverlayPanel.Visible = widgetMode;

            if (widgetMode)
            {
                widgetOverlayPanel.BringToFront();
            }
            else
            {
                LayoutDashboard();
            }
        }

        private void form1_Resize(object? sender, EventArgs e)
        {
            if (!uiInitialized)
            {
                return;
            }

            UpdateMaximizeButton();
            LayoutDashboard();

            if (WindowState == FormWindowState.Minimized)
            {
                widgetController?.HideToTray();
            }
        }

        private void UpdateMaximizeButton()
        {
            if (maximizeButton is null || maximizeButton.IsDisposed)
            {
                return;
            }

            bool isMaximized = WindowState == FormWindowState.Maximized;
            maximizeButton.Glyph = isMaximized ? VectorGlyphKind.Restore : VectorGlyphKind.Maximize;
            maximizeButton.AccessibleName = isMaximized ? "Pencereyi geri yükle" : "Pencereyi büyüt";
            Padding = isMaximized ? Padding.Empty : new Padding(1);
        }

        private void ToggleMaximizedState()
        {
            WindowState = WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
            UpdateMaximizeButton();
            LayoutDashboard();
        }

        private void AttachWindowDragEvents(Control control)
        {
            control.MouseDown += titleBar_MouseDown;
            control.MouseMove += titleBar_MouseMove;
            control.MouseUp += titleBar_MouseUp;
            control.DoubleClick += (_, _) =>
            {
                if (widgetController is not { IsWidgetMode: true })
                {
                    ToggleMaximizedState();
                }
            };
        }

        private void titleBar_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || widgetController is { IsWidgetMode: true })
            {
                return;
            }

            titleDragging = true;
            titleDragStart = System.Windows.Forms.Cursor.Position;
        }

        private void titleBar_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!titleDragging || widgetController is { IsWidgetMode: true })
            {
                return;
            }

            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                UpdateMaximizeButton();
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (WindowState != FormWindowState.Maximized)
            {
                using var borderPen = new Pen(CurrentPalette.OutlineVariant, 1F);
                e.Graphics.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }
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

                if (left && top) { message.Result = (IntPtr)HtTopLeft; return; }
                if (right && top) { message.Result = (IntPtr)HtTopRight; return; }
                if (left && bottom) { message.Result = (IntPtr)HtBottomLeft; return; }
                if (right && bottom) { message.Result = (IntPtr)HtBottomRight; return; }
                if (left) { message.Result = (IntPtr)HtLeft; return; }
                if (right) { message.Result = (IntPtr)HtRight; return; }
                if (top) { message.Result = (IntPtr)HtTop; return; }
                if (bottom) { message.Result = (IntPtr)HtBottom; return; }
            }

            base.WndProc(ref message);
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
            appSettings.RefreshIntervalSeconds = intervalNumericUpDown.Value;
            appSettings.CriticalTemperatureCelsius = criticalTemperatureNumericUpDown.Value;
            appSettings.UseTemperatureColors = temperatureColorsTile.Toggle.Checked;
            appSettings.StartWithWindows = startWithWindowsTile.Toggle.Checked;
            appSettings.Theme = darkThemeTile.Toggle.Checked ? ThemeMode.Dark : ThemeMode.Light;

            try
            {
                appSettings.Save();
            }
            catch (IOException ex)
            {
                footerStatusLabel.Text = $"Ayarlar kaydedilemedi: {ex.Message}";
            }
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

        private void exitMenuItem_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private static string FormatTemperature(float? value)
        {
            return value is float temperature
                ? $"{temperature.ToString("F1", TurkishCulture)} °C"
                : "-- °C";
        }

        private static string FormatPercentage(float? value)
        {
            return value is float percentage
                ? $"{percentage.ToString("F1", TurkishCulture)} %"
                : "-- %";
        }

        private static string FormatRate(float? value)
        {
            return value is float rate
                ? $"{rate.ToString("F1", TurkishCulture)} MB/s"
                : "--";
        }

        private static string FormatByteSize(long bytes)
        {
            const double gigabyte = 1024D * 1024D * 1024D;
            const double terabyte = gigabyte * 1024D;
            if (bytes >= terabyte)
            {
                return $"{(bytes / terabyte).ToString("0.0", TurkishCulture)} TB";
            }

            return $"{(bytes / gigabyte).ToString("0.0", TurkishCulture)} GB";
        }

        private static string ShortenHardwareName(string name)
        {
            return name
                .Replace("(R)", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("(TM)", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("12th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("13th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("14th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("  ", " ", StringComparison.Ordinal)
                .Trim();
        }

        private static string GetProcessorName()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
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

            return Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Bilinmeyen işlemci";
        }

        private sealed class CoreCardWidgets
        {
            public CoreCardWidgets(string coreName, ThemePalette palette)
            {
                Card = new AnimatedCardPanel
                {
                    CornerRadius = 12,
                    BorderWidth = 1
                };
                NameLabel = new Label
                {
                    AutoSize = true,
                    Font = UiFonts.TitleMd,
                    Text = coreName
                };
                TempLabel = new Label
                {
                    Font = UiFonts.MonoMd,
                    Text = "-- °C",
                    TextAlign = ContentAlignment.MiddleRight
                };
                UsageCaptionLabel = new Label
                {
                    AutoSize = true,
                    Font = UiFonts.BodySm,
                    Text = "Kullanım"
                };
                LoadLabel = new Label
                {
                    Font = UiFonts.MonoSm,
                    Text = "-- %",
                    TextAlign = ContentAlignment.MiddleRight
                };
                LoadBar = new RoundedProgressBar { Height = 6 };

                Card.Controls.AddRange(new Control[]
                {
                    NameLabel, TempLabel, UsageCaptionLabel, LoadLabel, LoadBar
                });

                ApplyPalette(palette);
            }

            public AnimatedCardPanel Card { get; }
            private Label NameLabel { get; }
            private Label TempLabel { get; }
            private Label UsageCaptionLabel { get; }
            private Label LoadLabel { get; }
            private RoundedProgressBar LoadBar { get; }

            public void Layout()
            {
                int w = Card.ClientSize.Width;
                NameLabel.Location = new Point(14, 12);
                TempLabel.Bounds = new Rectangle(Math.Max(70, w - 104), 10, 90, 24);

                UsageCaptionLabel.Location = new Point(14, 42);
                LoadLabel.Bounds = new Rectangle(Math.Max(70, w - 94), 40, 80, 20);

                LoadBar.Bounds = new Rectangle(14, 68, Math.Max(30, w - 28), 6);
            }

            public void ApplyPalette(ThemePalette palette)
            {
                Card.ParentSurfaceColor = palette.SurfaceLow;
                Card.NormalBackColor = palette.SurfaceContainer;
                Card.HoverBackColor = palette.SurfaceHigh;
                Card.BackColor = palette.SurfaceContainer;
                Card.DefaultBorderColor = palette.OutlineVariant;
                Card.BorderColor = palette.OutlineVariant;

                NameLabel.ForeColor = palette.OnSurface;
                UsageCaptionLabel.ForeColor = palette.OnSurfaceVariant;
                LoadBar.ParentSurfaceColor = palette.SurfaceContainer;
                LoadBar.TrackColor = palette.SurfaceHighest;
                Card.Invalidate();
            }

            public void Update(CoreMetric core, float threshold, bool useTempColors, ThemePalette palette)
            {
                TempLabel.Text = FormatTemperature(core.Temperature);
                LoadLabel.Text = FormatPercentage(core.Load);

                if (core.Temperature is float temp)
                {
                    if (!useTempColors)
                    {
                        TempLabel.ForeColor = palette.OnSurface;
                    }
                    else if (temp >= threshold)
                    {
                        TempLabel.ForeColor = palette.Critical;
                    }
                    else if (temp >= 65F)
                    {
                        TempLabel.ForeColor = palette.Warning;
                    }
                    else
                    {
                        TempLabel.ForeColor = palette.Success;
                    }
                }
                else
                {
                    TempLabel.ForeColor = palette.OnSurfaceVariant;
                }

                if (core.Load is float load)
                {
                    LoadLabel.ForeColor = palette.OnSurface;
                    LoadBar.Value = load;
                    LoadBar.FillColor = palette.Primary;
                }
                else
                {
                    LoadLabel.ForeColor = palette.OnSurfaceVariant;
                    LoadBar.Value = 0F;
                    LoadBar.FillColor = palette.OutlineVariant;
                }
            }
        }

        private sealed class PreferenceTile
        {
            public PreferenceTile(string labelText)
            {
                Container = new AnimatedCardPanel
                {
                    CornerRadius = 12,
                    BorderWidth = 1,
                    EnableHover = true,
                    Cursor = Cursors.Hand
                };
                Title = new Label
                {
                    AutoEllipsis = true,
                    Font = UiFonts.BodyMd,
                    Text = labelText,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand
                };
                Toggle = new ModernToggleSwitch();

                Container.Click += (_, _) => Toggle.Checked = !Toggle.Checked;
                Title.Click += (_, _) => Toggle.Checked = !Toggle.Checked;

                Container.Controls.Add(Title);
                Container.Controls.Add(Toggle);
            }

            public AnimatedCardPanel Container { get; }
            public Label Title { get; }
            public ModernToggleSwitch Toggle { get; }

            public void Layout()
            {
                int w = Container.ClientSize.Width;
                int h = Container.ClientSize.Height;
                Toggle.Location = new Point(w - Toggle.Width - 12, (h - Toggle.Height) / 2);
                Title.Bounds = new Rectangle(12, 4, Math.Max(40, Toggle.Left - 18), h - 8);
            }

            public void ApplyPalette(ThemePalette palette)
            {
                Container.ParentSurfaceColor = palette.SurfaceLow;
                Container.NormalBackColor = palette.SurfaceContainer;
                Container.HoverBackColor = palette.SurfaceHigh;
                Container.BackColor = palette.SurfaceContainer;
                Container.DefaultBorderColor = palette.OutlineVariant;
                Container.BorderColor = palette.OutlineVariant;
                Title.ForeColor = palette.OnSurface;
                Toggle.ApplyPalette(palette, palette.SurfaceContainer);
                Container.Invalidate();
            }
        }
    }
}
