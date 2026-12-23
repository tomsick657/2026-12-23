using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using WpfApp1.Models;

namespace WpfApp1.Services;

public interface ISettingsService
{
    string SettingsFilePath { get; }
    AppSettings Load();
    void Save(AppSettings settings);
    AppSettings ResetToDefault();
}

/// <summary>
/// 以 JSON 格式持久化儲存應用程式組態至 %LocalAppData%\TaiwanEnvMonitor\settings.json
/// </summary>
public class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string SettingsFilePath { get; }

    public JsonSettingsService(string? customFilePath = null)
    {
        SettingsFilePath = customFilePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TaiwanEnvMonitor",
            "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    NormalizeSettings(loaded);
                    return loaded;
                }
            }
        }
        catch
        {
            // 若設定檔損毀則回傳預設設定
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        NormalizeSettings(settings);
        string? dir = Path.GetDirectoryName(SettingsFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsFilePath, json, new UTF8Encoding(false));
    }

    public AppSettings ResetToDefault()
    {
        var defaults = new AppSettings();
        Save(defaults);
        return defaults;
    }

    private static void NormalizeSettings(AppSettings s)
    {
        s.AutoRefreshIntervalMinutes = Math.Clamp(s.AutoRefreshIntervalMinutes, 1, 120);
        s.HttpTimeoutSeconds = Math.Clamp(s.HttpTimeoutSeconds, 2, 60);
        s.MaxRetryCount = Math.Clamp(s.MaxRetryCount, 0, 5);
        s.AqiAlertThreshold = Math.Clamp(s.AqiAlertThreshold, 10, 500);
        s.Pm25AlertThreshold = Math.Clamp(s.Pm25AlertThreshold, 5, 300);
        s.UviAlertThreshold = Math.Clamp(s.UviAlertThreshold, 1, 15);
        s.GlassBlurRadius = Math.Clamp(s.GlassBlurRadius, 20, 120);
        s.GlassOpacity = Math.Clamp(s.GlassOpacity, 0.60, 0.96);
        s.GlowIntensity = Math.Clamp(s.GlowIntensity, 0.0, 1.0);
        if (string.IsNullOrWhiteSpace(s.DefaultExportDirectory))
        {
            s.DefaultExportDirectory = new AppSettings().DefaultExportDirectory;
        }
    }
}
