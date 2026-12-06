using System.Runtime.InteropServices;
using System.Windows.Forms.DataVisualization.Charting;

namespace Temp;

public sealed class ChartHistoryController
{
    private const int MaximumPoints = 180;
    private readonly IReadOnlyList<Chart> charts;
    private double windowSeconds = 60;

    public ChartHistoryController(IReadOnlyList<Chart> charts)
    {
        this.charts = charts;
    }

    public void SetWindow(double seconds)
    {
        windowSeconds = seconds;

        DateTime now = DateTime.Now;
        foreach (Chart chart in charts)
        {
            if (chart.IsDisposed ||
                chart.ChartAreas.FindByName("History") is not ChartArea area)
            {
                continue;
            }

            area.AxisX.Minimum = now.AddSeconds(-seconds).ToOADate();
            area.AxisX.Maximum = now.ToOADate();
        }
    }

    public void Update(HardwareMetrics metrics)
    {
        DateTime now = DateTime.Now;
        double xValue = now.ToOADate();
        foreach (Chart chart in charts)
        {
            if (chart.IsDisposed ||
                chart.ChartAreas.FindByName("History") is not ChartArea area ||
                chart.Series.Count == 0)
            {
                continue;
            }

            chart.SuspendLayout();
            try
            {
                foreach (Series series in chart.Series)
                {
                    float? value = series.Name switch
                    {
                        "CPU sıcaklığı" => metrics.CpuTemperature,
                        "CPU kullanımı" => metrics.CpuUsage,
                        "GPU sıcaklığı" => metrics.GpuTemperature,
                        "GPU kullanımı" => metrics.GpuUsage,
                        _ => null
                    };
                    AddPoint(series, xValue, value);
                }

                area.AxisX.LabelStyle.Format = "HH:mm:ss";
                area.AxisX.Minimum = GetOldestXValue(
                    chart.Series,
                    now.ToOADate());
                area.AxisX.Maximum = now.ToOADate();
            }
            finally
            {
                chart.ResumeLayout();
            }
        }
    }

    public void ExportPng(
        IWin32Window owner,
        Chart chart,
        Action<string> onSuccess)
    {
        using var dialog = new SaveFileDialog
        {
            AddExtension = true,
            DefaultExt = "png",
            FileName = $"hardware-history-{DateTime.Now:yyyyMMdd-HHmmss}.png",
            Filter = "PNG dosyası (*.png)|*.png",
            Title = "Grafiği dışa aktar"
        };

        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return;
        }

        try
        {
            chart.SaveImage(dialog.FileName, ChartImageFormat.Png);
            onSuccess(dialog.FileName);
        }
        catch (Exception ex) when (
            ex is IOException or ExternalException)
        {
            AppLogger.Error("Grafik dışa aktarılamadı.", ex);
            MessageBox.Show(
                owner,
                $"Grafik dışa aktarılamadı:\n{ex.Message}",
                "Dışa aktarma hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static void AddPoint(Series series, double x, float? value)
    {
        if (value is not float number)
        {
            return;
        }

        series.Points.AddXY(x, number);
        while (series.Points.Count > MaximumPoints)
        {
            series.Points.RemoveAt(0);
        }
    }

    private double GetOldestXValue(
        IEnumerable<Series> seriesCollection,
        double fallback)
    {
        double oldest = fallback;
        foreach (Series series in seriesCollection)
        {
            if (series.Points.Count > 0)
            {
                oldest = Math.Min(oldest, series.Points[0].XValue);
            }
        }

        return Math.Max(
            oldest,
            DateTime.Now.AddSeconds(-windowSeconds).ToOADate());
    }
}
