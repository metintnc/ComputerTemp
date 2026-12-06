using LibreHardwareMonitor.Hardware;

namespace Temp;

/// <summary>
/// Provides access to CPU, GPU, memory, and storage sensor data.
/// </summary>
public sealed class CpuMonitor : IDisposable
{
    private readonly Computer computer;
    private bool disposed;

    public CpuMonitor()
    {
        computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsStorageEnabled = true
        };

        computer.Open();
    }

    /// <summary>
    /// Gets the underlying hardware-monitoring computer instance.
    /// </summary>
    public Computer Computer => computer;

    public HardwareMetrics GetMetrics()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        float? cpuTemperature = null;
        float? cpuUsage = null;
        float? gpuTemperature = null;
        float? gpuUsage = null;
        string? cpuName = null;
        string? gpuName = null;
        float? memoryUsage = null;
        float? memoryUsedGb = null;
        float? memoryAvailableGb = null;
        float? diskRead = null;
        float? diskWrite = null;
        var coreMetrics = new Dictionary<string, CoreMetric>(StringComparer.OrdinalIgnoreCase);

        foreach (IHardware hardware in computer.Hardware)
        {
            hardware.Update();
            ReadHardware(
                hardware,
                ref cpuTemperature,
                ref cpuUsage,
                ref gpuTemperature,
                ref gpuUsage,
                ref cpuName,
                ref gpuName,
                ref memoryUsage,
                ref memoryUsedGb,
                ref memoryAvailableGb,
                ref diskRead,
                ref diskWrite,
                coreMetrics);
        }

        float? memoryTotalGb = null;
        if (memoryUsedGb.HasValue && memoryAvailableGb.HasValue)
        {
            memoryTotalGb = memoryUsedGb.Value + memoryAvailableGb.Value;
        }
        else
        {
            long totalBytes = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
            if (totalBytes > 0)
            {
                memoryTotalGb = (float)(totalBytes / (1024D * 1024D * 1024D));
                if (!memoryUsedGb.HasValue && memoryUsage.HasValue)
                {
                    memoryUsedGb = memoryTotalGb.Value * (memoryUsage.Value / 100F);
                }
            }
        }

        if (!memoryUsage.HasValue &&
            memoryUsedGb.HasValue &&
            memoryTotalGb is float totalGb &&
            totalGb > 0F)
        {
            memoryUsage = Math.Clamp(memoryUsedGb.Value / totalGb * 100F, 0F, 100F);
        }

        ReadSystemDriveCapacity(out long? diskUsedBytes, out long? diskTotalBytes);

        return new HardwareMetrics(
            cpuName,
            cpuTemperature,
            cpuUsage,
            gpuName,
            gpuTemperature,
            gpuUsage,
            memoryUsage,
            diskRead,
            diskWrite,
            coreMetrics.Values
                .OrderBy(metric => ExtractCoreNumber(metric.Name))
                .ThenBy(metric => metric.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            memoryUsedGb,
            memoryTotalGb,
            diskUsedBytes,
            diskTotalBytes);
    }

    /// <summary>
    /// Gets the preferred CPU package temperature, falling back to Core Average.
    /// </summary>
    /// <returns>The temperature in Celsius, or <c>null</c> when no matching sensor is available.</returns>
    public float? GetCpuTemperature()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        float? packageTemperature = null;
        float? coreAverageTemperature = null;

        foreach (IHardware hardware in computer.Hardware)
        {
            if (hardware.HardwareType != HardwareType.Cpu)
            {
                continue;
            }

            hardware.Update();
            FindPreferredTemperatureSensor(
                hardware,
                ref packageTemperature,
                ref coreAverageTemperature);
        }

        return packageTemperature ?? coreAverageTemperature;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        computer.Close();
        disposed = true;
        GC.SuppressFinalize(this);
    }

    private static void ReadHardware(
        IHardware hardware,
        ref float? cpuTemperature,
        ref float? cpuUsage,
        ref float? gpuTemperature,
        ref float? gpuUsage,
        ref string? cpuName,
        ref string? gpuName,
        ref float? memoryUsage,
        ref float? memoryUsedGb,
        ref float? memoryAvailableGb,
        ref float? diskRead,
        ref float? diskWrite,
        Dictionary<string, CoreMetric> coreMetrics)
    {
        if (hardware.HardwareType == HardwareType.Cpu)
        {
            cpuName ??= hardware.Name;
        }
        else if (IsGpu(hardware.HardwareType))
        {
            gpuName ??= hardware.Name;
        }

        foreach (ISensor sensor in hardware.Sensors)
        {
            if (!sensor.Value.HasValue)
            {
                continue;
            }

            float value = sensor.Value.Value;

            if (hardware.HardwareType == HardwareType.Cpu &&
                sensor.SensorType == SensorType.Temperature)
            {
                cpuTemperature = Max(cpuTemperature, value);
                AddCoreMetric(coreMetrics, sensor.Name, temperature: value);
            }
            else if (hardware.HardwareType == HardwareType.Cpu &&
                     sensor.SensorType == SensorType.Load)
            {
                if (string.Equals(
                        sensor.Name.Trim(),
                        "CPU Total",
                        StringComparison.OrdinalIgnoreCase))
                {
                    cpuUsage = sensor.Value.Value;
                }
                else if (cpuUsage is null)
                {
                    cpuUsage = sensor.Value.Value;
                }

                AddCoreMetric(coreMetrics, sensor.Name, load: value);
            }
            else if (IsGpu(hardware.HardwareType) &&
                     sensor.SensorType == SensorType.Temperature)
            {
                gpuTemperature = Max(gpuTemperature, value);
            }
            else if (IsGpu(hardware.HardwareType) &&
                     sensor.SensorType == SensorType.Load)
            {
                gpuUsage = Max(gpuUsage, value);
            }
            else if (hardware.HardwareType == HardwareType.Memory &&
                     sensor.SensorType == SensorType.Load)
            {
                if (string.Equals(sensor.Name.Trim(), "Memory", StringComparison.OrdinalIgnoreCase))
                {
                    memoryUsage = value;
                }
                else if (memoryUsage is null &&
                         !sensor.Name.Contains("virtual", StringComparison.OrdinalIgnoreCase))
                {
                    memoryUsage = Max(memoryUsage, value);
                }
            }
            else if (hardware.HardwareType == HardwareType.Memory &&
                     sensor.SensorType == SensorType.Data)
            {
                string trimmed = sensor.Name.Trim();
                if (string.Equals(trimmed, "Memory Used", StringComparison.OrdinalIgnoreCase))
                {
                    memoryUsedGb = value;
                }
                else if (string.Equals(trimmed, "Memory Available", StringComparison.OrdinalIgnoreCase))
                {
                    memoryAvailableGb = value;
                }
            }
            else if (hardware.HardwareType == HardwareType.Storage &&
                     sensor.SensorType == SensorType.Throughput)
            {
                if (sensor.Name.Contains("read", StringComparison.OrdinalIgnoreCase))
                {
                    diskRead = Max(diskRead, value);
                }
                else if (sensor.Name.Contains("write", StringComparison.OrdinalIgnoreCase))
                {
                    diskWrite = Max(diskWrite, value);
                }
            }
        }

        foreach (IHardware subHardware in hardware.SubHardware)
        {
            subHardware.Update();
            ReadHardware(
                subHardware,
                ref cpuTemperature,
                ref cpuUsage,
                ref gpuTemperature,
                ref gpuUsage,
                ref cpuName,
                ref gpuName,
                ref memoryUsage,
                ref memoryUsedGb,
                ref memoryAvailableGb,
                ref diskRead,
                ref diskWrite,
                coreMetrics);
        }
    }

    private static void ReadSystemDriveCapacity(
        out long? usedBytes,
        out long? totalBytes)
    {
        usedBytes = null;
        totalBytes = null;
        try
        {
            string? root = Path.GetPathRoot(Environment.SystemDirectory);
            if (string.IsNullOrWhiteSpace(root))
            {
                return;
            }

            var drive = new DriveInfo(root);
            if (!drive.IsReady || drive.TotalSize <= 0)
            {
                return;
            }

            totalBytes = drive.TotalSize;
            usedBytes = Math.Max(0L, drive.TotalSize - drive.AvailableFreeSpace);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Ignore drive access errors when querying system drive capacity.
        }
    }

    private static int ExtractCoreNumber(string coreName)
    {
        int spaceIndex = coreName.LastIndexOf(' ');
        if (spaceIndex >= 0 &&
            int.TryParse(coreName[(spaceIndex + 1)..], out int number))
        {
            return number;
        }

        return int.MaxValue;
    }

    private static void FindPreferredTemperatureSensor(
        IHardware hardware,
        ref float? packageTemperature,
        ref float? coreAverageTemperature)
    {
        foreach (ISensor sensor in hardware.Sensors)
        {
            if (sensor.SensorType != SensorType.Temperature ||
                !sensor.Value.HasValue ||
                !float.IsFinite(sensor.Value.Value))
            {
                continue;
            }

            if (string.Equals(
                    sensor.Name.Trim(),
                    "CPU Package",
                    StringComparison.OrdinalIgnoreCase))
            {
                packageTemperature ??= sensor.Value.Value;
            }
            else if (string.Equals(
                         sensor.Name.Trim(),
                         "Core Average",
                         StringComparison.OrdinalIgnoreCase))
            {
                coreAverageTemperature ??= sensor.Value.Value;
            }
        }

        foreach (IHardware subHardware in hardware.SubHardware)
        {
            subHardware.Update();
            FindPreferredTemperatureSensor(
                subHardware,
                ref packageTemperature,
                ref coreAverageTemperature);
        }
    }

    private static bool IsGpu(HardwareType hardwareType)
    {
        return hardwareType is HardwareType.GpuNvidia
            or HardwareType.GpuAmd
            or HardwareType.GpuIntel;
    }

    private static float Max(float? current, float value)
    {
        return current is null ? value : Math.Max(current.Value, value);
    }

    private static void AddCoreMetric(
        Dictionary<string, CoreMetric> coreMetrics,
        string sensorName,
        float? temperature = null,
        float? load = null)
    {
        int digitStart = -1;
        for (int i = sensorName.Length - 1; i >= 0; i--)
        {
            if (!char.IsDigit(sensorName[i]))
            {
                continue;
            }

            digitStart = i;
            while (digitStart > 0 && char.IsDigit(sensorName[digitStart - 1]))
            {
                digitStart--;
            }

            break;
        }

        if (digitStart < 0 ||
            !int.TryParse(sensorName[digitStart..], out int coreNumber))
        {
            return;
        }

        string name = $"Core {coreNumber}";
        coreMetrics.TryGetValue(name, out CoreMetric? current);
        coreMetrics[name] = new CoreMetric(
            name,
            temperature ?? current?.Temperature,
            load ?? current?.Load);
    }
}

public sealed record HardwareMetrics(
    string? CpuName,
    float? CpuTemperature,
    float? CpuUsage,
    string? GpuName,
    float? GpuTemperature,
    float? GpuUsage,
    float? MemoryUsage,
    float? DiskRead,
    float? DiskWrite,
    IReadOnlyList<CoreMetric> Cores,
    float? MemoryUsedGb = null,
    float? MemoryTotalGb = null,
    long? DiskUsedBytes = null,
    long? DiskTotalBytes = null);

public sealed record CoreMetric(
    string Name,
    float? Temperature,
    float? Load);
