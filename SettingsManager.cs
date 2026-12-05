using System.Text.Json;
using Microsoft.Win32;

namespace EyeDim;

internal sealed class AppSettings
{
    public int DimPercent { get; set; } = 50;
    public Dictionary<string, int> MonitorDimPercents { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public int GetEffectiveDimPercent(string deviceName)
    {
        if (MonitorDimPercents.TryGetValue(deviceName, out int value))
        {
            return value <= 0 ? 0 : Math.Clamp(value, 10, 90);
        }

        return Math.Clamp(DimPercent, 10, 90);
    }

    public bool HasCustomMonitorSettings => MonitorDimPercents.Count > 0;

    public void SetAllMonitorsDimPercent(int percent)
    {
        DimPercent = Math.Clamp(percent, 10, 90);
        MonitorDimPercents.Clear();
    }

    public void SetMonitorDimPercent(string deviceName, int? percent)
    {
        if (percent is null)
        {
            MonitorDimPercents.Remove(deviceName);
        }
        else if (percent.Value <= 0)
        {
            MonitorDimPercents[deviceName] = 0;
        }
        else
        {
            MonitorDimPercents[deviceName] = Math.Clamp(percent.Value, 10, 90);
        }
    }

    public void EnableAllDisabledMonitors()
    {
        List<string> disabledKeys = MonitorDimPercents
            .Where(kv => kv.Value <= 0)
            .Select(kv => kv.Key)
            .ToList();

        foreach (string key in disabledKeys)
        {
            MonitorDimPercents.Remove(key);
        }
    }
}

internal static class SettingsManager
{
    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "EyeDim";

    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppName);

    private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                string json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings is not null)
                {
                    settings.DimPercent = Math.Clamp(settings.DimPercent, 10, 90);
                    settings.MonitorDimPercents = settings.MonitorDimPercents is null
                        ? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                        : new Dictionary<string, int>(settings.MonitorDimPercents, StringComparer.OrdinalIgnoreCase);
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to default settings if file is unreadable or corrupt.
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            settings.DimPercent = Math.Clamp(settings.DimPercent, 10, 90);
            Directory.CreateDirectory(SettingsDir);
            string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Ignore persistence errors so dimming continues uninterrupted.
        }
    }

    public static bool IsAutoStartEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: false);
            return key?.GetValue(AppName) is string value && !string.IsNullOrWhiteSpace(value);
        }
        catch
        {
            return false;
        }
    }

    public static void SetAutoStart(bool enabled)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: true);
            if (key is null)
            {
                return;
            }

            if (enabled)
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath))
                {
                    key.SetValue(AppName, $"\"{exePath}\"");
                }
            }
            else
            {
                key.DeleteValue(AppName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry permission errors.
        }
    }
}
