using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Windows.Security.Credentials;

namespace QuickTranslator
{
    public class AppSettings
    {
        public string ActiveEngine { get; set; } = "DoubleTake";
        public string FallbackEngine { get; set; } = "None";
        public bool AutoFallback { get; set; } = true;
        public int SpeedWindowMs { get; set; } = 550;
        public string DefaultSourceLang { get; set; } = "auto";
        public string DefaultTargetLang { get; set; } = "zh-CN";
        public string SecondaryTargetLang { get; set; } = "en";
        public bool SmartBiDirectional { get; set; } = true;

        // Dynamic Language MRU order
        public List<string> RecentLanguages { get; set; } = new List<string>
        {
            "zh-CN",
            "en",
            "ja",
            "es",
            "fr",
            "de",
            "ko",
            "ru"
        };

        public string PopupPosition { get; set; } = "Near Cursor";
        public bool AutoDismiss { get; set; } = false;
        public bool LaunchAtStartup { get; set; } = true;
        public bool ShowTrayIcon { get; set; } = true;
        public bool IsHotkeyPaused { get; set; } = false;
        public bool SaveHistoryAcrossSessions { get; set; } = true;

        // Gaming / App Exclusion
        public bool DisableInFullscreen { get; set; } = true;
        public List<string> ExcludedProcesses { get; set; } = new List<string>();

        // Official DoubleTake Hybrid Cloud Engine
        public string DeviceId { get; set; } = string.Empty;
        public string CloudApiBaseUrl { get; set; } = "https://h-beyond.com/doubletake-api";
        public string CloudMode { get; set; } = "fast"; // "fast" | "hybrid" | "llm"
        public string CloudRegion { get; set; } = string.Empty; // "cn" | "global" (detected from OS HomeGeographicRegion)
        public bool CloudRegionLocked { get; set; } = false;

        // Custom OpenAI-Compatible LLM (BYOK)
        public string CustomLlmBaseUrl { get; set; } = "https://api.openai.com/v1";
        public string CustomLlmModel { get; set; } = "gpt-4o-mini";

        // DeepL
        public bool DeepLIsPro { get; set; } = false;

        // In-memory secret caching (hydrated from Windows PasswordVault; never persisted to settings.json)
        [JsonIgnore] public string CloudRecoveryKey { get; set; } = string.Empty;
        [JsonIgnore] public string CustomLlmApiKey { get; set; } = string.Empty;
        [JsonIgnore] public string DeepLApiKey { get; set; } = string.Empty;
        [JsonIgnore] public string BaiduAppId { get; set; } = string.Empty;
        [JsonIgnore] public string BaiduSecretKey { get; set; } = string.Empty;
        [JsonIgnore] public string PapagoClientId { get; set; } = string.Empty;
        [JsonIgnore] public string PapagoClientSecret { get; set; } = string.Empty;
        [JsonIgnore] public string YandexApiKey { get; set; } = string.Empty;
        [JsonIgnore] public string YoudaoAppKey { get; set; } = string.Empty;
        [JsonIgnore] public string YoudaoAppSecret { get; set; } = string.Empty;
    }

    public static class SettingsManager
    {
        public const string DefaultCloudApiBaseUrl = "https://h-beyond.com/doubletake-api";

        public static readonly string[] ValidEngines = new[]
        {
            "DoubleTake",
            "CustomLLM",
            "DeepL",
            "Baidu",
            "Papago",
            "Yandex",
            "Youdao"
        };

        private static readonly string ConfigFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".doubletake");
        private static readonly string ConfigPath = Path.Combine(ConfigFolder, "settings.json");
        private const string VaultResource = "DoubleTake_Credentials";

        public static readonly (string Code, string DisplayName)[] LanguageCatalog = new[]
        {
            ("zh-CN", "Chinese (Simplified) · 中文"),
            ("en", "English · 英语"),
            ("ja", "Japanese · 日本語"),
            ("es", "Spanish · Español"),
            ("fr", "French · Français"),
            ("de", "German · Deutsch"),
            ("ko", "Korean · 한국어"),
            ("ru", "Russian · Русский")
        };

        private static AppSettings _current;

        public static AppSettings Current
        {
            get
            {
                if (_current == null)
                    LoadSettings();
                return _current;
            }
        }

        public static void RecordLanguageUsed(string langCode)
        {
            if (string.IsNullOrWhiteSpace(langCode)) return;

            var list = Current.RecentLanguages ?? new List<string>();
            list.RemoveAll(x => x.Equals(langCode, StringComparison.OrdinalIgnoreCase));
            list.Insert(0, langCode);

            foreach (var item in LanguageCatalog)
            {
                if (!list.Contains(item.Code, StringComparer.OrdinalIgnoreCase))
                    list.Add(item.Code);
            }

            Current.RecentLanguages = list;
            SaveSettings();
        }

        public static void LoadSettings()
        {
            bool migrated = false;
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    _current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
                else
                {
                    _current = new AppSettings();
                    migrated = true;
                }

                // Migrate legacy removed unofficial engines (Google / Bing) cleanly
                if (string.IsNullOrWhiteSpace(_current.ActiveEngine) ||
                    !ValidEngines.Contains(_current.ActiveEngine, StringComparer.OrdinalIgnoreCase))
                {
                    _current.ActiveEngine = "DoubleTake";
                    migrated = true;
                }

                if (string.IsNullOrWhiteSpace(_current.FallbackEngine) ||
                    (_current.FallbackEngine != "None" &&
                     !ValidEngines.Contains(_current.FallbackEngine, StringComparer.OrdinalIgnoreCase)))
                {
                    _current.FallbackEngine = "None";
                    migrated = true;
                }

                if (string.IsNullOrWhiteSpace(_current.DeviceId))
                {
                    _current.DeviceId = $"dt-win-{Guid.NewGuid():N}";
                    migrated = true;
                }

                if (string.IsNullOrWhiteSpace(_current.CloudApiBaseUrl))
                {
                    _current.CloudApiBaseUrl = DefaultCloudApiBaseUrl;
                    migrated = true;
                }

                if (string.IsNullOrWhiteSpace(_current.CloudMode) ||
                    (_current.CloudMode != "fast" && _current.CloudMode != "hybrid" && _current.CloudMode != "llm"))
                {
                    _current.CloudMode = "fast";
                    migrated = true;
                }

                if (string.IsNullOrWhiteSpace(_current.CloudRegion) ||
                    (_current.CloudRegion != "cn" && _current.CloudRegion != "global"))
                {
                    _current.CloudRegion = PackageIdentityHelper.DetectDefaultCloudRegion();
                    migrated = true;
                }

                if (string.IsNullOrWhiteSpace(_current.CustomLlmBaseUrl))
                    _current.CustomLlmBaseUrl = "https://api.openai.com/v1";

                if (string.IsNullOrWhiteSpace(_current.CustomLlmModel))
                    _current.CustomLlmModel = "gpt-4o-mini";

                if (_current.RecentLanguages == null || _current.RecentLanguages.Count == 0)
                {
                    _current.RecentLanguages = LanguageCatalog.Select(x => x.Code).ToList();
                }

                // Load secrets from Windows PasswordVault (migrate legacy license key entry if present)
                LoadVaultSecret("DoubleTake_RecoveryKey", v => _current.CloudRecoveryKey = v);
                if (string.IsNullOrWhiteSpace(_current.CloudRecoveryKey))
                {
                    LoadVaultSecret("DoubleTake_LicenseKey", v =>
                    {
                        if (!string.IsNullOrWhiteSpace(v))
                        {
                            _current.CloudRecoveryKey = v;
                            migrated = true;
                        }
                    });
                }
                LoadVaultSecret("CustomLLM_ApiKey", v => _current.CustomLlmApiKey = v);
                LoadVaultSecret("DeepL_ApiKey", v => _current.DeepLApiKey = v);
                LoadVaultSecret("Baidu_AppId", v => _current.BaiduAppId = v);
                LoadVaultSecret("Baidu_SecretKey", v => _current.BaiduSecretKey = v);
                LoadVaultSecret("Papago_ClientId", v => _current.PapagoClientId = v);
                LoadVaultSecret("Papago_ClientSecret", v => _current.PapagoClientSecret = v);
                LoadVaultSecret("Yandex_ApiKey", v => _current.YandexApiKey = v);
                LoadVaultSecret("Youdao_AppKey", v => _current.YoudaoAppKey = v);
                LoadVaultSecret("Youdao_AppSecret", v => _current.YoudaoAppSecret = v);

                if (migrated)
                {
                    SaveSettings();
                }
            }
            catch
            {
                _current = new AppSettings
                {
                    DeviceId = $"dt-win-{Guid.NewGuid():N}"
                };
            }
        }

        public static void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(ConfigFolder);
                var clone = new AppSettings
                {
                    ActiveEngine = _current.ActiveEngine,
                    FallbackEngine = _current.FallbackEngine,
                    AutoFallback = _current.AutoFallback,
                    SpeedWindowMs = _current.SpeedWindowMs,
                    DefaultSourceLang = _current.DefaultSourceLang,
                    DefaultTargetLang = _current.DefaultTargetLang,
                    SecondaryTargetLang = _current.SecondaryTargetLang,
                    SmartBiDirectional = _current.SmartBiDirectional,
                    RecentLanguages = _current.RecentLanguages ?? new List<string>(),
                    PopupPosition = _current.PopupPosition,
                    AutoDismiss = _current.AutoDismiss,
                    LaunchAtStartup = _current.LaunchAtStartup,
                    ShowTrayIcon = _current.ShowTrayIcon,
                    IsHotkeyPaused = _current.IsHotkeyPaused,
                    SaveHistoryAcrossSessions = _current.SaveHistoryAcrossSessions,
                    DisableInFullscreen = _current.DisableInFullscreen,
                    ExcludedProcesses = _current.ExcludedProcesses ?? new List<string>(),
                    DeviceId = _current.DeviceId,
                    CloudApiBaseUrl = _current.CloudApiBaseUrl,
                    CloudMode = _current.CloudMode,
                    CloudRegion = _current.CloudRegion,
                    CloudRegionLocked = _current.CloudRegionLocked,
                    CustomLlmBaseUrl = _current.CustomLlmBaseUrl,
                    CustomLlmModel = _current.CustomLlmModel,
                    DeepLIsPro = _current.DeepLIsPro
                };

                string json = JsonSerializer.Serialize(clone, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConfigPath, json);

                // Save secrets into Windows PasswordVault
                SaveVaultSecret("DoubleTake_RecoveryKey", _current.CloudRecoveryKey);
                SaveVaultSecret("CustomLLM_ApiKey", _current.CustomLlmApiKey);
                SaveVaultSecret("DeepL_ApiKey", _current.DeepLApiKey);
                SaveVaultSecret("Baidu_AppId", _current.BaiduAppId);
                SaveVaultSecret("Baidu_SecretKey", _current.BaiduSecretKey);
                SaveVaultSecret("Papago_ClientId", _current.PapagoClientId);
                SaveVaultSecret("Papago_ClientSecret", _current.PapagoClientSecret);
                SaveVaultSecret("Yandex_ApiKey", _current.YandexApiKey);
                SaveVaultSecret("Youdao_AppKey", _current.YoudaoAppKey);
                SaveVaultSecret("Youdao_AppSecret", _current.YoudaoAppSecret);
            }
            catch { }
        }

        private static void LoadVaultSecret(string key, Action<string> assign)
        {
            try
            {
                var vault = new PasswordVault();
                var cred = vault.Retrieve(VaultResource, key);
                if (cred != null)
                {
                    cred.RetrievePassword();
                    assign(cred.Password);
                }
            }
            catch { }
        }

        private static void SaveVaultSecret(string key, string value)
        {
            try
            {
                var vault = new PasswordVault();
                try
                {
                    var existing = vault.Retrieve(VaultResource, key);
                    if (existing != null) vault.Remove(existing);
                }
                catch { }

                if (!string.IsNullOrWhiteSpace(value))
                {
                    vault.Add(new PasswordCredential(VaultResource, key, value));
                }
            }
            catch { }
        }
    }
}
