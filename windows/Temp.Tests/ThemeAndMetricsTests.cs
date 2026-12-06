using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Temp;
using Xunit;

namespace Temp.Tests;

public sealed class ThemeAndMetricsTests
{
    [Fact]
    public void ThemePaletteReturnsExpectedDarkAndLightTokens()
    {
        ThemePalette dark = ThemePalette.Get(ThemeMode.Dark);
        ThemePalette light = ThemePalette.Get(ThemeMode.Light);

        Assert.Equal(ThemeMode.Dark, dark.Mode);
        Assert.Equal(Color.FromArgb(0x0F, 0x14, 0x18), dark.Surface);
        Assert.Equal(Color.FromArgb(0x17, 0x1C, 0x20), dark.SurfaceLow);
        Assert.Equal(Color.FromArgb(0x8E, 0xD5, 0xFF), dark.Primary);
        Assert.Equal(Color.FromArgb(0x34, 0xD3, 0x99), dark.Success);
        Assert.Equal(Color.FromArgb(0xFB, 0x92, 0x3C), dark.Warning);
        Assert.Equal(Color.FromArgb(0xF8, 0x71, 0x71), dark.Critical);

        Assert.Equal(ThemeMode.Light, light.Mode);
        Assert.Equal(Color.FromArgb(0xF5, 0xFA, 0xFF), light.Surface);
        Assert.Equal(Color.FromArgb(0xEF, 0xF4, 0xF9), light.SurfaceLow);
        Assert.Equal(Color.FromArgb(0x00, 0x66, 0x8A), light.Primary);
    }

    [Fact]
    public void HardwareMetricsSupportsTenArgumentAndExtendedConstruction()
    {
        var legacy = new HardwareMetrics(
            "CPU",
            65.0F,
            25.0F,
            "GPU",
            55.0F,
            15.0F,
            50.0F,
            1.2F,
            0.4F,
            Array.Empty<CoreMetric>());

        Assert.Null(legacy.MemoryUsedGb);
        Assert.Null(legacy.MemoryTotalGb);
        Assert.Null(legacy.DiskUsedBytes);
        Assert.Null(legacy.DiskTotalBytes);

        var extended = new HardwareMetrics(
            "CPU",
            65.0F,
            25.0F,
            "GPU",
            55.0F,
            15.0F,
            50.0F,
            1.2F,
            0.4F,
            Array.Empty<CoreMetric>(),
            MemoryUsedGb: 8.5F,
            MemoryTotalGb: 16.0F,
            DiskUsedBytes: 100_000_000_000L,
            DiskTotalBytes: 500_000_000_000L);

        Assert.Equal(8.5F, extended.MemoryUsedGb);
        Assert.Equal(16.0F, extended.MemoryTotalGb);
        Assert.Equal(100_000_000_000L, extended.DiskUsedBytes);
        Assert.Equal(500_000_000_000L, extended.DiskTotalBytes);
    }

    [Fact]
    public void Form1ConstructsShowsResizesAndClosesWithoutException()
    {
        Exception? threadException = null;
        using var done = new ManualResetEventSlim();

        var staThread = new Thread(() =>
        {
            try
            {
                using var form = new Form1();
                form.ShowInTaskbar = false;
                form.CreateControl();
                form.Show();
                Application.DoEvents();
                form.Size = new Size(960, 720);
                Application.DoEvents();
                form.Close();
            }
            catch (Exception ex)
            {
                threadException = ex;
            }
            finally
            {
                done.Set();
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        Assert.True(done.Wait(TimeSpan.FromSeconds(15)));
        Assert.Null(threadException);
    }

    [Fact]
    public void Form1RunsFullMessageLoopWithHighDpiPaintAndTabSwitching()
    {
        Exception? threadException = null;
        bool stayedOpen = false;
        using var done = new ManualResetEventSlim();

        var staThread = new Thread(() =>
        {
            ThreadExceptionEventHandler threadExceptionHandler = (_, args) =>
            {
                threadException ??= args.Exception;
                Application.ExitThread();
            };

            try
            {
                try
                {
                    Application.SetHighDpiMode(HighDpiMode.SystemAware);
                }
                catch (InvalidOperationException)
                {
                }

                Application.EnableVisualStyles();
                try
                {
                    Application.SetCompatibleTextRenderingDefault(false);
                }
                catch (InvalidOperationException)
                {
                }

                Application.ThreadException += threadExceptionHandler;

                using var form = new Form1();
                form.ShowInTaskbar = false;

                int step = 0;
                using var stepTimer = new System.Windows.Forms.Timer { Interval = 250 };
                stepTimer.Tick += (_, _) =>
                {
                    step++;
                    if (step == 1)
                    {
                        Control? chartsBtn = FindButtonByText(form, "Grafikler");
                        chartsBtn?.Focus();
                        chartsBtn?.GetType()
                            .GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                            ?.Invoke(chartsBtn, new object[] { EventArgs.Empty });
                    }
                    else if (step == 2)
                    {
                        form.Size = new Size(960, 720);
                        Control? homeBtn = FindButtonByText(form, "Ana Sayfa");
                        homeBtn?.GetType()
                            .GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                            ?.Invoke(homeBtn, new object[] { EventArgs.Empty });
                    }
                    else if (step >= 4)
                    {
                        stepTimer.Stop();
                        stayedOpen = !form.IsDisposed && form.Visible;
                        form.Close();
                    }
                };
                stepTimer.Start();

                Application.Run(form);
            }
            catch (Exception ex)
            {
                threadException ??= ex;
            }
            finally
            {
                Application.ThreadException -= threadExceptionHandler;
                done.Set();
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        Assert.True(done.Wait(TimeSpan.FromSeconds(15)));
        Assert.Null(threadException);
        Assert.True(stayedOpen);
    }

    private static Control? FindButtonByText(Control root, string text)
    {
        foreach (Control child in root.Controls)
        {
            if (child.Text == text)
            {
                return child;
            }

            Control? nested = FindButtonByText(child, text);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}
