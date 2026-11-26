using System.Diagnostics;

namespace Temp;

public enum SafetyAction
{
    AlertOnly,
    ShutdownWindows,
    RunExecutable
}

public sealed class SafetyMonitor
{
    private readonly float thresholdCelsius;
    private readonly TimeSpan sustainedDuration;
    private readonly SafetyAction action;
    private readonly string? executablePath;
    private readonly bool testMode;
    private DateTimeOffset? dangerousSince;
    private bool actionTriggered;

    public SafetyMonitor(
        float thresholdCelsius,
        TimeSpan sustainedDuration,
        SafetyAction action,
        string? executablePath = null,
        bool testMode = true)
    {
        if (!float.IsFinite(thresholdCelsius) ||
            thresholdCelsius < 85 ||
            thresholdCelsius > 115)
        {
            throw new ArgumentOutOfRangeException(nameof(thresholdCelsius));
        }

        if (sustainedDuration <= TimeSpan.Zero ||
            sustainedDuration > TimeSpan.FromHours(1))
        {
            throw new ArgumentOutOfRangeException(nameof(sustainedDuration));
        }

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action));
        }

        this.thresholdCelsius = thresholdCelsius;
        this.sustainedDuration = sustainedDuration;
        this.action = action;
        this.executablePath = executablePath;
        this.testMode = testMode;
    }

    public bool Observe(float temperatureCelsius, Action<string> alert)
    {
        ArgumentNullException.ThrowIfNull(alert);

        if (!float.IsFinite(temperatureCelsius))
        {
            throw new ArgumentOutOfRangeException(nameof(temperatureCelsius));
        }

        if (temperatureCelsius < thresholdCelsius)
        {
            dangerousSince = null;
            actionTriggered = false;
            return false;
        }

        dangerousSince ??= DateTimeOffset.UtcNow;
        if (actionTriggered ||
            DateTimeOffset.UtcNow - dangerousSince.Value < sustainedDuration)
        {
            return false;
        }

        actionTriggered = true;
        string message =
            $"CPU sıcaklığı {temperatureCelsius:F1} °C değerinde " +
            $"{sustainedDuration.TotalSeconds:F0} saniye kaldı.";
        alert(message);
        ExecuteAction();
        return true;
    }

    private void ExecuteAction()
    {
        if (testMode && action != SafetyAction.AlertOnly)
        {
            AppLogger.Warning(
                $"Güvenlik eylemi test modu nedeniyle atlandı: {action}.");
            return;
        }

        switch (action)
        {
            case SafetyAction.AlertOnly:
                return;
            case SafetyAction.ShutdownWindows:
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown.exe",
                    Arguments = "/s /t 30 /c \"CPU sıcaklığı kritik seviyede\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                return;
            case SafetyAction.RunExecutable:
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    throw new InvalidOperationException(
                        "Güvenlik eylemi için çalıştırılacak dosya yolu belirtilmedi.");
                }

                string fullPath = Path.GetFullPath(executablePath);
                if (!Path.IsPathFullyQualified(executablePath) ||
                    !string.Equals(
                        Path.GetExtension(fullPath),
                        ".exe",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Güvenlik eylemi yalnızca tam yolu belirtilmiş .exe dosyalarını çalıştırabilir.");
                }

                if (!File.Exists(fullPath))
                {
                    throw new FileNotFoundException(
                        "Güvenlik eylemi için seçilen .exe dosyası bulunamadı.",
                        fullPath);
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = fullPath,
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(fullPath)
                        ?? AppContext.BaseDirectory
                });
                return;
            default:
                throw new InvalidOperationException(
                    $"Desteklenmeyen güvenlik eylemi: {action}.");
        }
    }
}
