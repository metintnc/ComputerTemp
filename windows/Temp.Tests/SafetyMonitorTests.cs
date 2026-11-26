using System;
using System.Threading;
using Temp;
using Xunit;

namespace Temp.Tests;

public sealed class SafetyMonitorTests
{
    [Fact]
    public void TestModeDoesNotExecuteDestructiveAction()
    {
        var monitor = new SafetyMonitor(
            90,
            TimeSpan.FromMilliseconds(1),
            SafetyAction.ShutdownWindows,
            testMode: true);
        string? alert = null;

        Assert.False(monitor.Observe(95, value => alert = value));
        Thread.Sleep(10);
        Assert.True(monitor.Observe(95, value => alert = value));
        Assert.NotNull(alert);
    }

    [Fact]
    public void FallingBelowThresholdRearmsMonitor()
    {
        var monitor = new SafetyMonitor(
            90,
            TimeSpan.FromMilliseconds(1),
            SafetyAction.AlertOnly);
        int alerts = 0;

        monitor.Observe(95, _ => alerts++);
        Thread.Sleep(10);
        Assert.True(monitor.Observe(95, _ => alerts++));
        Assert.False(monitor.Observe(80, _ => alerts++));
        Thread.Sleep(10);
        Assert.False(monitor.Observe(95, _ => alerts++));
        Thread.Sleep(10);
        Assert.True(monitor.Observe(95, _ => alerts++));
        Assert.Equal(2, alerts);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(84)]
    [InlineData(116)]
    public void RejectsUnsafeTemperatureThreshold(float threshold)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SafetyMonitor(
                threshold,
                TimeSpan.FromSeconds(5),
                SafetyAction.AlertOnly));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3601)]
    public void RejectsUnsafeSustainedDuration(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SafetyMonitor(
                95,
                TimeSpan.FromSeconds(seconds),
                SafetyAction.AlertOnly));
    }

    [Fact]
    public void RejectsUnknownAction()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SafetyMonitor(
                95,
                TimeSpan.FromSeconds(5),
                (SafetyAction)int.MaxValue));
    }

    [Fact]
    public void RefusesToRunNonExecutableOrRelativePath()
    {
        var monitor = new SafetyMonitor(
            90,
            TimeSpan.FromMilliseconds(1),
            SafetyAction.RunExecutable,
            "document.txt",
            testMode: false);

        Assert.False(monitor.Observe(95, _ => { }));
        Thread.Sleep(10);

        Assert.Throws<InvalidOperationException>(
            () => monitor.Observe(95, _ => { }));
    }

    [Fact]
    public void RejectsNonFiniteTemperatureSamples()
    {
        var monitor = new SafetyMonitor(
            95,
            TimeSpan.FromSeconds(10),
            SafetyAction.AlertOnly);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => monitor.Observe(float.NaN, _ => { }));
    }
}
