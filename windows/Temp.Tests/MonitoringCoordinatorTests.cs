using System;
using System.Threading;
using Temp;
using Xunit;

namespace Temp.Tests;

public sealed class MonitoringCoordinatorTests
{
    [Fact]
    public void ContinuesMonitoringAfterUnexpectedReadException()
    {
        int reads = 0;
        using var failureReported = new ManualResetEventSlim();
        using var metricsReceived = new ManualResetEventSlim();
        var metrics = new HardwareMetrics(
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            Array.Empty<CoreMetric>());
        using var coordinator = new MonitoringCoordinator(
            () =>
            {
                if (Interlocked.Increment(ref reads) == 1)
                {
                    throw new ArgumentException("unexpected hardware error");
                }

                return metrics;
            },
            _ => metricsReceived.Set(),
            exception =>
            {
                Assert.IsType<ArgumentException>(exception);
                failureReported.Set();
            });

        Assert.True(coordinator.SetInterval(0.01M));
        coordinator.Start();

        try
        {
            Assert.True(failureReported.Wait(TimeSpan.FromSeconds(2)));
            Assert.True(metricsReceived.Wait(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            coordinator.Stop();
            Assert.True(SpinWait.SpinUntil(
                () => !coordinator.IsRunning,
                TimeSpan.FromSeconds(2)));
        }

        Assert.True(reads >= 2);
    }
}
