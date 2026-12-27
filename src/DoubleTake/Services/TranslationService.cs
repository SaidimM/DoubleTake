using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace QuickTranslator
{
    public class TranslationResult
    {
        public bool Success { get; set; }
        public string TranslatedText { get; set; }
        public string MtDraft { get; set; }
        public bool Refined { get; set; }
        public string EngineUsed { get; set; }
        public string ProviderDetail { get; set; }
        public string QuotaSummary { get; set; }
        public string ErrorMessage { get; set; }
        public long LatencyMs { get; set; }
    }

    public class LicenseActivationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string QuotaSummary { get; set; }
        public string ExpiresAt { get; set; }
    }

    public class TranslationService
    {
        public event Action<string> EngineStatusChanged;

        private static readonly HttpClient client;

        static TranslationService()
        {
            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.All,
                PooledConnectionLifetime = TimeSpan.FromMinutes(15),
                EnableMultipleHttp2Connections = true
            };
            client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
            client.DefaultRequestHeaders.Add("User-Agent", "DoubleTake/1.0 (Windows)");
        }

        private void ReportEngineStatus(string status)
        {
            try { EngineStatusChanged?.Invoke(status); }
            catch { }
        }

        public async Task<string> TranslateAsync(
            string text,
            string targetLang = null,
            string sourceLang = null,
            string engine = null,
            CancellationToken cancellationToken = default)
        {
            var res = await TranslateDetailedAsync(text, targetLang, sourceLang, engine, cancellationToken);
            if (res.Success && !string.IsNullOrWhiteSpace(res.TranslatedText))
                return res.TranslatedText;
            return res.ErrorMessage ?? "Translation failed.";
        }

        public async Task<TranslationResult> TranslateDetailedAsync(
            string text,
            string targetLang = null,
            string sourceLang = null,
            string engine = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var config = SettingsManager.Current;
            targetLang ??= config.DefaultTargetLang;
            sourceLang ??= config.DefaultSourceLang;

            string primaryEngine = !string.IsNullOrWhiteSpace(engine) ? engine : config.ActiveEngine;
            ReportEngineStatus($"{primaryEngine} · Translating…");

            var sw = Stopwatch.StartNew();
            var primaryResult = await ExecuteEngineAsync(primaryEngine, text, targetLang, sourceLang, cancellationToken);
            sw.Stop();
            primaryResult.LatencyMs = sw.ElapsedMilliseconds;

            cancellationToken.ThrowIfCancellationRequested();

            if (primaryResult.Success && !string.IsNullOrWhiteSpace(primaryResult.TranslatedText))
            {
                string historyEngine = primaryResult.Refined
                    ? $"{primaryResult.EngineUsed} (Refined)"
                    : primaryResult.EngineUsed;
                HistoryService.AddEntry(text, primaryResult.TranslatedText, targetLang, historyEngine, sourceLang);
                ReportEngineStatus(BuildStatusLabel(primaryResult, isFallback: false));
                return primaryResult;
            }

            // Optional fallback ONLY to another user-configured engine (no unofficial endpoints)
            if (config.AutoFallback &&
                !string.IsNullOrWhiteSpace(config.FallbackEngine) &&
                !config.FallbackEngine.Equals("None", StringComparison.OrdinalIgnoreCase) &&
                !config.FallbackEngine.Equals(primaryEngine, StringComparison.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                ReportEngineStatus($"{primaryEngine} failed · trying {config.FallbackEngine}…");

                var fbSw = Stopwatch.StartNew();
                var fallbackResult = await ExecuteEngineAsync(config.FallbackEngine, text, targetLang, sourceLang, cancellationToken);
                fbSw.Stop();
                fallbackResult.LatencyMs = fbSw.ElapsedMilliseconds;

                cancellationToken.ThrowIfCancellationRequested();
                if (fallbackResult.Success && !string.IsNullOrWhiteSpace(fallbackResult.TranslatedText))
                {
                    HistoryService.AddEntry(text, fallbackResult.TranslatedText, targetLang, fallbackResult.EngineUsed, sourceLang);
                    ReportEngineStatus(BuildStatusLabel(fallbackResult, isFallback: true));
                    return fallbackResult;
                }
            }

            return primaryResult;
        }

        public async Task<TranslationResult> RefineAsync(
            string sourceText,
            string draftText,
            string targetLang,
            string sourceLang = "auto",
            string engine = null,
            string style = "natural",
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var config = SettingsManager.Current;
            string active = !string.IsNullOrWhiteSpace(engine) ? engine : config.ActiveEngine;
            var sw = Stopwatch.StartNew();

            try
            {
                TranslationResult res;
                if (active.Equals("CustomLLM", StringComparison.OrdinalIgnoreCase))
                {
                    res = await ExecuteCustomLlmRefineAsync(sourceText, draftText, targetLang, sourceLang, style, cancellationToken);
                }
                else
                {
                    res = await ExecuteDoubleTakeRefineAsync(sourceText, draftText, targetLang, sourceLang, style, cancellationToken);
                }

                sw.Stop();
                res.LatencyMs = sw.ElapsedMilliseconds;

                if (res.Success && !string.IsNullOrWhiteSpace(res.TranslatedText))
                {
                    res.MtDraft = draftText;
                    res.Refined = true;
                    HistoryService.AddEntry(sourceText, res.TranslatedText, targetLang, $"{res.EngineUsed} (Refined)", sourceLang);
                }
                return res;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                if (cancellationToken.IsCancellationRequested)
                    throw new OperationCanceledException(cancellationToken);
                return new TranslationResult
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    EngineUsed = active,
                    LatencyMs = sw.ElapsedMilliseconds
                };
            }
        }

        public async Task<TranslationResult> TestProviderAsync(string engine)
        {
            var sw = Stopwatch.StartNew();
            var res = await ExecuteEngineAsync(engine, "Zero friction. Instant clarity.", "zh-CN", "en");
            sw.Stop();
            res.LatencyMs = sw.ElapsedMilliseconds;
            return res;
        }

        public async Task<LicenseActivationResult> ActivateLicenseAsync(string licenseKey, CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            string baseUrl = GetCloudBaseUrl(config);
            string normalizedKey = licenseKey?.Trim().ToUpperInvariant() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(normalizedKey))
            {
                return new LicenseActivationResult { Success = false, Message = "Enter a valid license key (DT-XXXX-XXXX-XXXX)." };
            }

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/license/activate");
                var payload = JsonSerializer.Serialize(new
                {
                    licenseKey = normalizedKey,
                    deviceId = config.DeviceId,
                    deviceName = Environment.MachineName
                });
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                var resp = await client.SendAsync(req, cancellationToken);
                var body = await resp.Content.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;

                if (!resp.IsSuccessStatusCode)
                {
                    string err = TryGetString(root, "message") ?? TryGetString(root, "error") ?? $"Activation failed (HTTP {(int)resp.StatusCode})";
                    return new LicenseActivationResult { Success = false, Message = err };
                }

                config.CloudLicenseKey = normalizedKey;
                SettingsManager.SaveSettings();

                string expiresAt = TryGetString(root, "expiresAt") ?? string.Empty;
                int usedDevices = root.TryGetProperty("devicesUsed", out var du) ? du.GetInt32() : 1;
                int maxDevices = root.TryGetProperty("maxDevices", out var md) ? md.GetInt32() : 3;
                string quotaText = FormatQuotaFromElement(root);

                string expShort = expiresAt.Length >= 10 ? expiresAt.Substring(0, 10) : expiresAt;
                return new LicenseActivationResult
                {
                    Success = true,
                    ExpiresAt = expiresAt,
                    QuotaSummary = quotaText,
                    Message = $"✓ 1-Year Pass active ({usedDevices}/{maxDevices} devices · expires {expShort})"
                };
            }
            catch (Exception ex)
            {
                return new LicenseActivationResult { Success = false, Message = $"Activation error: {ex.Message}" };
            }
        }

        public async Task<(bool Success, string Summary)> FetchQuotaAsync(CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            string baseUrl = GetCloudBaseUrl(config);
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/v1/quota");
                AttachCloudHeaders(req, config);

                var resp = await client.SendAsync(req, cancellationToken);
                var body = await resp.Content.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(body);

                if (!resp.IsSuccessStatusCode)
                {
                    string err = TryGetString(doc.RootElement, "message") ?? $"HTTP {(int)resp.StatusCode}";
                    return (false, err);
                }

                return (true, FormatQuotaFromElement(doc.RootElement));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        private async Task<TranslationResult> ExecuteEngineAsync(
            string engine,
            string text,
            string targetLang,
            string sourceLang,
            CancellationToken cancellationToken = default)
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                return engine switch
                {
                    "DoubleTake" => await ExecuteDoubleTakeCloudAsync(text, targetLang, sourceLang, cancellationToken),
                    "CustomLLM" => await ExecuteCustomLlmAsync(text, targetLang, sourceLang, cancellationToken),
                    "DeepL" => await ExecuteDeepLAsync(text, targetLang, sourceLang, cancellationToken),
                    "Baidu" => await ExecuteBaiduAsync(text, targetLang, sourceLang, cancellationToken),
                    "Papago" => await ExecutePapagoAsync(text, targetLang, sourceLang, cancellationToken),
                    "Yandex" => await ExecuteYandexAsync(text, targetLang, sourceLang, cancellationToken),
                    "Youdao" => await ExecuteYoudaoAsync(text, targetLang, sourceLang, cancellationToken),
                    _ => await ExecuteDoubleTakeCloudAsync(text, targetLang, sourceLang, cancellationToken)
                };
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (cancellationToken.IsCancellationRequested)
                    throw new OperationCanceledException(cancellationToken);

                string message = ex.Message;
                if (ex is TaskCanceledException || ex is TimeoutException || message.Contains("Timeout") || message.Contains("canceled"))
                {
                    message = "Translation request timed out. Please check your network connection.";
                }
                return new TranslationResult { Success = false, ErrorMessage = message, EngineUsed = engine };
            }
        }

        // 1. ── Official DoubleTake Hybrid Cloud Engine ──────────────────────
        private async Task<TranslationResult> ExecuteDoubleTakeCloudAsync(
            string text,
            string targetLang,
            string sourceLang,
            CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            string baseUrl = GetCloudBaseUrl(config);

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/translate");
            AttachCloudHeaders(req, config);

            var payload = JsonSerializer.Serialize(new
            {
                text = text,
                sourceLang = string.IsNullOrWhiteSpace(sourceLang) ? "auto" : sourceLang,
                targetLang = string.IsNullOrWhiteSpace(targetLang) ? "zh-CN" : targetLang,
                task = "translate",
                mode = string.IsNullOrWhiteSpace(config.CloudMode) ? "fast" : config.CloudMode,
                region = string.IsNullOrWhiteSpace(config.CloudRegion) ? "auto" : config.CloudRegion,
                stream = false
            });
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (!resp.IsSuccessStatusCode)
            {
                string errMsg = TryGetString(root, "message")
                    ?? TryGetString(root, "error")
                    ?? $"DoubleTake Cloud HTTP {(int)resp.StatusCode}";
                return new TranslationResult
                {
                    Success = false,
                    ErrorMessage = errMsg,
                    EngineUsed = "DoubleTake",
                    QuotaSummary = FormatQuotaFromElement(root)
                };
            }

            string translated = TryGetString(root, "translatedText");
            if (string.IsNullOrWhiteSpace(translated))
            {
                return new TranslationResult { Success = false, ErrorMessage = "Empty translation result.", EngineUsed = "DoubleTake" };
            }

            return new TranslationResult
            {
                Success = true,
                TranslatedText = translated,
                MtDraft = TryGetString(root, "mtDraft"),
                Refined = root.TryGetProperty("refined", out var rf) && rf.ValueKind == JsonValueKind.True,
                EngineUsed = "DoubleTake",
                ProviderDetail = TryGetString(root, "provider"),
                QuotaSummary = FormatQuotaFromElement(root)
            };
        }

        private async Task<TranslationResult> ExecuteDoubleTakeRefineAsync(
            string sourceText,
            string draftText,
            string targetLang,
            string sourceLang,
            string style,
            CancellationToken cancellationToken)
        {
            var config = SettingsManager.Current;
            string baseUrl = GetCloudBaseUrl(config);

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/v1/refine");
            AttachCloudHeaders(req, config);

            var payload = JsonSerializer.Serialize(new
            {
                sourceText = sourceText,
                draftText = draftText,
                sourceLang = string.IsNullOrWhiteSpace(sourceLang) ? "auto" : sourceLang,
                targetLang = string.IsNullOrWhiteSpace(targetLang) ? "zh-CN" : targetLang,
                region = string.IsNullOrWhiteSpace(config.CloudRegion) ? "auto" : config.CloudRegion,
                style = string.IsNullOrWhiteSpace(style) ? "natural" : style,
                stream = false
            });
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (!resp.IsSuccessStatusCode)
            {
                string errMsg = TryGetString(root, "message")
                    ?? TryGetString(root, "error")
                    ?? $"Refine failed (HTTP {(int)resp.StatusCode})";
                return new TranslationResult { Success = false, ErrorMessage = errMsg, EngineUsed = "DoubleTake" };
            }

            string refined = TryGetString(root, "translatedText");
            if (string.IsNullOrWhiteSpace(refined))
                return new TranslationResult { Success = false, ErrorMessage = "Empty refine result.", EngineUsed = "DoubleTake" };

            return new TranslationResult
            {
                Success = true,
                TranslatedText = refined,
                MtDraft = draftText,
                Refined = true,
                EngineUsed = "DoubleTake",
                ProviderDetail = TryGetString(root, "provider"),
                QuotaSummary = FormatQuotaFromElement(root)
            };
        }

        // 2. ── Custom OpenAI-Compatible LLM (BYOK Direct-to-Provider) ───────
        private async Task<TranslationResult> ExecuteCustomLlmAsync(
            string text,
            string targetLang,
            string sourceLang,
            CancellationToken cancellationToken = default)
        {
            string sysPrompt =
                $"You are a native-level translator. Translate the user text into {targetLang}. " +
                "Preserve technical accuracy, handle long sentences naturally, and transcreate slogans/idioms rather than translating word-for-word. " +
                "Output ONLY the translation with no notes or quotes.";
            return await CallOpenAiCompatibleAsync(sysPrompt, text, refined: true, cancellationToken);
        }

        private async Task<TranslationResult> ExecuteCustomLlmRefineAsync(
            string sourceText,
            string draftText,
            string targetLang,
            string sourceLang,
            string style,
            CancellationToken cancellationToken)
        {
            string sysPrompt =
                $"You are a native-level translator and transcreator. Given the source text and a draft translation, produce the best {targetLang} translation ({style}). " +
                "Fix stiff phrasing, handle long multi-clause sentences smoothly, and transcreate slogans naturally. Output ONLY the final translation with no notes or quotes.";
            string userPrompt = $"Source ({sourceLang}):\n{sourceText}\n\nDraft ({targetLang}):\n{draftText}";
            return await CallOpenAiCompatibleAsync(sysPrompt, userPrompt, refined: true, cancellationToken);
        }

        private async Task<TranslationResult> CallOpenAiCompatibleAsync(
            string systemPrompt,
            string userPrompt,
            bool refined,
            CancellationToken cancellationToken)
        {
            var config = SettingsManager.Current;
            string baseUrl = (config.CustomLlmBaseUrl ?? string.Empty).Trim().TrimEnd('/');
            string model = (config.CustomLlmModel ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(model))
            {
                return new TranslationResult
                {
                    Success = false,
                    ErrorMessage = "Custom LLM Base URL and Model are required in Settings.",
                    EngineUsed = "CustomLLM"
                };
            }

            string endpoint = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/chat/completions";

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            if (!string.IsNullOrWhiteSpace(config.CustomLlmApiKey))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.CustomLlmApiKey.Trim());
            }

            var payload = JsonSerializer.Serialize(new
            {
                model = model,
                temperature = 0.2,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                }
            });
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);

            if (!resp.IsSuccessStatusCode)
            {
                return new TranslationResult
                {
                    Success = false,
                    ErrorMessage = $"Custom LLM HTTP {(int)resp.StatusCode}: {TruncateError(body)}",
                    EngineUsed = "CustomLLM"
                };
            }

            using var doc = JsonDocument.Parse(body);
            string content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString()?.Trim();

            if (string.IsNullOrWhiteSpace(content))
            {
                return new TranslationResult { Success = false, ErrorMessage = "Custom LLM returned empty output.", EngineUsed = "CustomLLM" };
            }

            return new TranslationResult
            {
                Success = true,
                TranslatedText = content,
                Refined = refined,
                EngineUsed = "CustomLLM",
                ProviderDetail = model
            };
        }

        // 3. ── DeepL (BYOK API Key) ─────────────────────────────────────────
        private async Task<TranslationResult> ExecuteDeepLAsync(string text, string targetLang, string sourceLang, CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            if (string.IsNullOrWhiteSpace(config.DeepLApiKey))
                return new TranslationResult { Success = false, ErrorMessage = "DeepL API Key is missing in Settings.", EngineUsed = "DeepL" };

            var endpoint = config.DeepLIsPro ? "https://api.deepl.com/v2/translate" : "https://api-free.deepl.com/v2/translate";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("Authorization", $"DeepL-Auth-Key {config.DeepLApiKey.Trim()}");

            var tl = targetLang.ToUpper().Split('-')[0];
            if (targetLang.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) || targetLang.Equals("zh", StringComparison.OrdinalIgnoreCase)) tl = "ZH";
            if (targetLang.Equals("en", StringComparison.OrdinalIgnoreCase)) tl = "EN-US";

            request.Content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("text", text),
                new KeyValuePair<string, string>("target_lang", tl)
            });

            var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                return new TranslationResult { Success = false, ErrorMessage = $"DeepL error ({(int)response.StatusCode}): {TruncateError(body)}", EngineUsed = "DeepL" };

            using var doc = JsonDocument.Parse(body);
            var translated = doc.RootElement.GetProperty("translations")[0].GetProperty("text").GetString();
            return new TranslationResult { Success = true, TranslatedText = translated, EngineUsed = "DeepL" };
        }

        // 4. ── Baidu Fanyi (BYOK AppID + SecretKey) ─────────────────────────
        private async Task<TranslationResult> ExecuteBaiduAsync(string text, string targetLang, string sourceLang, CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            if (string.IsNullOrWhiteSpace(config.BaiduAppId) || string.IsNullOrWhiteSpace(config.BaiduSecretKey))
                return new TranslationResult { Success = false, ErrorMessage = "Baidu AppID & SecretKey required.", EngineUsed = "Baidu" };

            string salt = new Random().Next(100000, 999999).ToString();
            string rawSign = config.BaiduAppId.Trim() + text + salt + config.BaiduSecretKey.Trim();
            string sign = ComputeMD5(rawSign);

            string from = sourceLang == "auto" ? "auto" : NormalizeBaiduLang(sourceLang);
            string to = NormalizeBaiduLang(targetLang);

            var url = $"https://fanyi-api.baidu.com/api/trans/vip/translate?q={HttpUtility.UrlEncode(text)}&from={from}&to={to}&appid={config.BaiduAppId.Trim()}&salt={salt}&sign={sign}";
            var response = await client.GetAsync(url, cancellationToken);
            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error_code", out var errCode))
            {
                string msg = doc.RootElement.TryGetProperty("error_msg", out var errMsg) ? errMsg.GetString() : errCode.GetString();
                return new TranslationResult { Success = false, ErrorMessage = $"Baidu Error {errCode}: {msg}", EngineUsed = "Baidu" };
            }

            var transResults = doc.RootElement.GetProperty("trans_result");
            var sb = new StringBuilder();
            for (int i = 0; i < transResults.GetArrayLength(); i++)
            {
                if (i > 0) sb.AppendLine();
                sb.Append(transResults[i].GetProperty("dst").GetString());
            }

            return new TranslationResult { Success = true, TranslatedText = sb.ToString(), EngineUsed = "Baidu" };
        }

        // 5. ── Naver Papago (BYOK ClientID + ClientSecret) ──────────────────
        private async Task<TranslationResult> ExecutePapagoAsync(string text, string targetLang, string sourceLang, CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            if (string.IsNullOrWhiteSpace(config.PapagoClientId) || string.IsNullOrWhiteSpace(config.PapagoClientSecret))
                return new TranslationResult { Success = false, ErrorMessage = "Naver Papago ClientID & Secret required.", EngineUsed = "Papago" };

            var from = sourceLang == "auto" ? "auto" : (sourceLang.StartsWith("zh") ? "zh-CN" : sourceLang);
            var to = targetLang.StartsWith("zh") ? "zh-CN" : (targetLang == "ko" ? "ko" : targetLang);

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://openapi.naver.com/v1/papago/n2mt");
            request.Headers.Add("X-Naver-Client-Id", config.PapagoClientId.Trim());
            request.Headers.Add("X-Naver-Client-Secret", config.PapagoClientSecret.Trim());

            request.Content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("source", from == "auto" ? "en" : from),
                new KeyValuePair<string, string>("target", to),
                new KeyValuePair<string, string>("text", text)
            });

            var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new TranslationResult { Success = false, ErrorMessage = $"Papago error ({(int)response.StatusCode}): {TruncateError(body)}", EngineUsed = "Papago" };

            using var doc = JsonDocument.Parse(body);
            var resultText = doc.RootElement.GetProperty("message").GetProperty("result").GetProperty("translatedText").GetString();
            return new TranslationResult { Success = true, TranslatedText = resultText, EngineUsed = "Papago" };
        }

        // 6. ── Yandex Translate (BYOK API Key) ──────────────────────────────
        private async Task<TranslationResult> ExecuteYandexAsync(string text, string targetLang, string sourceLang, CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            if (string.IsNullOrWhiteSpace(config.YandexApiKey))
                return new TranslationResult { Success = false, ErrorMessage = "Yandex API Key required.", EngineUsed = "Yandex" };

            var tl = targetLang.Split('-')[0];
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://translate.api.cloud.yandex.net/translate/v2/translate");
            request.Headers.Add("Authorization", $"Api-Key {config.YandexApiKey.Trim()}");

            var reqBody = JsonSerializer.Serialize(new
            {
                targetLanguageCode = tl,
                texts = new[] { text }
            });
            request.Content = new StringContent(reqBody, Encoding.UTF8, "application/json");

            var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new TranslationResult { Success = false, ErrorMessage = $"Yandex error: {TruncateError(body)}", EngineUsed = "Yandex" };

            using var doc = JsonDocument.Parse(body);
            var resultText = doc.RootElement.GetProperty("translations")[0].GetProperty("text").GetString();
            return new TranslationResult { Success = true, TranslatedText = resultText, EngineUsed = "Yandex" };
        }

        // 7. ── Youdao Translate (BYOK AppKey + AppSecret) ───────────────────
        private async Task<TranslationResult> ExecuteYoudaoAsync(string text, string targetLang, string sourceLang, CancellationToken cancellationToken = default)
        {
            var config = SettingsManager.Current;
            if (string.IsNullOrWhiteSpace(config.YoudaoAppKey) || string.IsNullOrWhiteSpace(config.YoudaoAppSecret))
                return new TranslationResult { Success = false, ErrorMessage = "Youdao AppKey & Secret required.", EngineUsed = "Youdao" };

            string curtime = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            string salt = Guid.NewGuid().ToString();
            string input = text.Length <= 20 ? text : (text.Substring(0, 10) + text.Length + text.Substring(text.Length - 10));
            string signStr = config.YoudaoAppKey.Trim() + input + salt + curtime + config.YoudaoAppSecret.Trim();
            string sign = ComputeSHA256(signStr);

            string from = sourceLang == "auto" ? "auto" : sourceLang.Split('-')[0];
            string to = targetLang.StartsWith("zh") ? "zh-CHS" : targetLang.Split('-')[0];

            var pairs = new List<KeyValuePair<string, string>>
            {
                new("q", text),
                new("from", from),
                new("to", to),
                new("appKey", config.YoudaoAppKey.Trim()),
                new("salt", salt),
                new("sign", sign),
                new("signType", "v3"),
                new("curtime", curtime)
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://openapi.youdao.com/api")
            {
                Content = new FormUrlEncodedContent(pairs)
            };

            var response = await client.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            using var doc = JsonDocument.Parse(body);
            var errorCode = doc.RootElement.GetProperty("errorCode").GetString();
            if (errorCode != "0")
                return new TranslationResult { Success = false, ErrorMessage = $"Youdao Error Code: {errorCode}", EngineUsed = "Youdao" };

            var trans = doc.RootElement.GetProperty("translation")[0].GetString();
            return new TranslationResult { Success = true, TranslatedText = trans, EngineUsed = "Youdao" };
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private static string GetCloudBaseUrl(AppSettings config)
        {
            string raw = string.IsNullOrWhiteSpace(config.CloudApiBaseUrl)
                ? SettingsManager.DefaultCloudApiBaseUrl
                : config.CloudApiBaseUrl.Trim();
            return raw.TrimEnd('/');
        }

        private static void AttachCloudHeaders(HttpRequestMessage req, AppSettings config)
        {
            req.Headers.Add("X-Device-Id", config.DeviceId);
            if (!string.IsNullOrWhiteSpace(config.CloudLicenseKey))
            {
                req.Headers.Add("X-License-Key", config.CloudLicenseKey.Trim());
            }
        }

        private static string BuildStatusLabel(TranslationResult res, bool isFallback)
        {
            string label = res.Refined ? $"{res.EngineUsed} · AI Refined" : $"{res.EngineUsed} Engine";
            if (isFallback) label += " (fallback)";
            return label;
        }

        private static string TryGetString(JsonElement elem, string prop)
        {
            if (elem.ValueKind == JsonValueKind.Object &&
                elem.TryGetProperty(prop, out var val) &&
                val.ValueKind == JsonValueKind.String)
            {
                return val.GetString();
            }
            return null;
        }

        private static string FormatQuotaFromElement(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("quota", out var q) || q.ValueKind != JsonValueKind.Object)
                return null;

            string tier = TryGetString(q, "tier") ?? "free";
            string period = TryGetString(q, "period") ?? "day";
            int remaining = q.TryGetProperty("remaining", out var rem) ? rem.GetInt32() : 0;
            int limit = q.TryGetProperty("limit", out var lim) ? lim.GetInt32() : 0;

            if (tier == "pass")
            {
                string exp = TryGetString(q, "passExpiresAt");
                string expShort = exp != null && exp.Length >= 10 ? $" · exp {exp.Substring(0, 10)}" : "";
                return $"1-Year Pass · {remaining}/{limit} left this {period}{expShort}";
            }
            return $"Free Tier · {remaining}/{limit} left today";
        }

        private static string TruncateError(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return "Empty error response";
            return body.Length > 180 ? body.Substring(0, 180) + "…" : body;
        }

        private static string ComputeMD5(string input)
        {
            using var md5 = MD5.Create();
            byte[] bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
                sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        private static string ComputeSHA256(string input)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
                sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        private static string NormalizeBaiduLang(string lang)
        {
            return lang switch
            {
                "zh-CN" or "zh" => "zh",
                "ja" => "jp",
                "ko" => "kor",
                "es" => "spa",
                "fr" => "fra",
                "ar" => "ara",
                _ => lang.Split('-')[0]
            };
        }
    }
}
