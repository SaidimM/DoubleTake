using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace QuickTranslator
{
    public class WalletSnapshotDto
    {
        public string WalletId { get; set; } = string.Empty;
        public string Tier { get; set; } = "trial"; // "trial" | "paid"
        public string Region { get; set; } = "global"; // "cn" | "global"
        public bool RegionLocked { get; set; }
        public int BalanceChars { get; set; }
        public int MaxCharsPerReq { get; set; } = 1000;
        public string RecoveryKeyHint { get; set; }
        public int? BilledChars { get; set; }
        public string RefineToken { get; set; }
        public int? RefineUsesRemaining { get; set; }

        public bool IsLowBalance => BalanceChars > 0 && BalanceChars < 5000;
        public bool IsDepleted => BalanceChars <= 0;

        public string FormatBalanceSummary()
        {
            string label = string.Equals(Tier, "paid", StringComparison.OrdinalIgnoreCase)
                ? "Prepaid Balance"
                : "Welcome Trial";
            return $"{label} · {BalanceChars:N0} chars";
        }
    }

    public class PackCatalogItemDto
    {
        public string PackId { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public int StandardChars { get; set; }
        public int SmartLlmEquivalentChars { get; set; }
        public string Currency { get; set; } = string.Empty;
        public int AmountMinor { get; set; }
        public string DisplayPrice { get; set; } = string.Empty;
        public string MsStoreProductId { get; set; }
    }

    public class CnOrderDto
    {
        public string OrderId { get; set; } = string.Empty;
        public string PackId { get; set; } = string.Empty;
        public string Channel { get; set; } = string.Empty;
        public int ExpectedChars { get; set; }
        public string QrCodeUrl { get; set; } = string.Empty;
        public string ExpiresAt { get; set; } = string.Empty;
        public string Status { get; set; } = "pending";
    }

    public class CnOrderPollResult
    {
        public string OrderId { get; set; } = string.Empty;
        public string Status { get; set; } = "pending";
        public string RecoveryKey { get; set; }
        public WalletSnapshotDto Wallet { get; set; }
    }

    public class MsStoreRedeemResult
    {
        public bool Success { get; set; }
        public int CreditedChars { get; set; }
        public string RecoveryKey { get; set; }
        public WalletSnapshotDto Wallet { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class CloudWalletService
    {
        public static event Action<WalletSnapshotDto> WalletUpdated;
        public static WalletSnapshotDto CurrentWallet { get; private set; }

        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        public static void UpdateFromSnapshot(WalletSnapshotDto snapshot)
        {
            if (snapshot == null) return;
            CurrentWallet = snapshot;

            var config = SettingsManager.Current;
            bool changed = false;
            if (!string.IsNullOrWhiteSpace(snapshot.Region) &&
                !string.Equals(config.CloudRegion, snapshot.Region, StringComparison.OrdinalIgnoreCase))
            {
                config.CloudRegion = snapshot.Region;
                changed = true;
            }
            if (config.CloudRegionLocked != snapshot.RegionLocked)
            {
                config.CloudRegionLocked = snapshot.RegionLocked;
                changed = true;
            }
            if (changed) SettingsManager.SaveSettings();

            try { WalletUpdated?.Invoke(snapshot); }
            catch { }
        }

        public static async Task<(bool Success, WalletSnapshotDto Wallet, string Error)> FetchWalletAsync(
            CancellationToken ct = default)
        {
            try
            {
                using var req = CreateCloudRequest(HttpMethod.Get, "/v1/wallet");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return (false, null, err);
                var wallet = ParseWalletFromParent(root);
                UpdateFromSnapshot(wallet);
                return (wallet != null, wallet, wallet == null ? "Missing wallet payload." : null);
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public static async Task<(bool Success, WalletSnapshotDto Wallet, string Error)> SwitchRegionAsync(
            string region,
            CancellationToken ct = default)
        {
            try
            {
                using var req = CreateCloudRequest(HttpMethod.Post, "/v1/wallet/region");
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { region }),
                    Encoding.UTF8,
                    "application/json");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return (false, null, err);
                var wallet = ParseWalletFromParent(root);
                UpdateFromSnapshot(wallet);
                return (true, wallet, null);
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public static async Task<(bool Success, WalletSnapshotDto Wallet, string Error)> AttachRecoveryKeyAsync(
            string recoveryKey,
            CancellationToken ct = default)
        {
            string normalized = recoveryKey?.Trim().ToUpperInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalized))
                return (false, null, "Enter a valid Recovery Key (DT-XXXX-XXXX-XXXX).");

            try
            {
                using var req = CreateCloudRequest(HttpMethod.Post, "/v1/wallet/attach");
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { recoveryKey = normalized }),
                    Encoding.UTF8,
                    "application/json");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return (false, null, err);

                SettingsManager.Current.CloudRecoveryKey = normalized;
                SettingsManager.SaveSettings();

                var wallet = ParseWalletFromParent(root);
                UpdateFromSnapshot(wallet);
                return (true, wallet, null);
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public static async Task<(bool Success, List<PackCatalogItemDto> Packs, string Error)> FetchCatalogAsync(
            string region,
            CancellationToken ct = default)
        {
            try
            {
                using var req = CreateCloudRequest(HttpMethod.Get, $"/v1/billing/catalog?region={Uri.EscapeDataString(region)}");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return (false, new List<PackCatalogItemDto>(), err);

                var list = new List<PackCatalogItemDto>();
                if (root.TryGetProperty("packs", out var packsEl) && packsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var p in packsEl.EnumerateArray())
                    {
                        list.Add(new PackCatalogItemDto
                        {
                            PackId = GetStr(p, "packId") ?? string.Empty,
                            Region = GetStr(p, "region") ?? region,
                            StandardChars = GetInt(p, "standardChars"),
                            SmartLlmEquivalentChars = GetInt(p, "smartLlmEquivalentChars"),
                            Currency = GetStr(p, "currency") ?? string.Empty,
                            AmountMinor = GetInt(p, "amountMinor"),
                            DisplayPrice = GetStr(p, "displayPrice") ?? string.Empty,
                            MsStoreProductId = GetStr(p, "msStoreProductId")
                        });
                    }
                }
                return (true, list, null);
            }
            catch (Exception ex)
            {
                return (false, new List<PackCatalogItemDto>(), ex.Message);
            }
        }

        public static async Task<(bool Success, CnOrderDto Order, string Error)> CreateCnOrderAsync(
            string packId,
            string channel,
            CancellationToken ct = default)
        {
            try
            {
                using var req = CreateCloudRequest(HttpMethod.Post, "/v1/billing/cn/orders");
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { packId, channel }),
                    Encoding.UTF8,
                    "application/json");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return (false, null, err);

                var order = new CnOrderDto
                {
                    OrderId = GetStr(root, "orderId") ?? string.Empty,
                    PackId = GetStr(root, "packId") ?? packId,
                    Channel = GetStr(root, "channel") ?? channel,
                    ExpectedChars = GetInt(root, "expectedChars"),
                    QrCodeUrl = GetStr(root, "qrCodeUrl") ?? string.Empty,
                    ExpiresAt = GetStr(root, "expiresAt") ?? string.Empty,
                    Status = GetStr(root, "status") ?? "pending"
                };
                return (true, order, null);
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public static async Task<(bool Success, CnOrderPollResult Result, string Error)> PollCnOrderAsync(
            string orderId,
            CancellationToken ct = default)
        {
            try
            {
                using var req = CreateCloudRequest(HttpMethod.Get, $"/v1/billing/cn/orders/{Uri.EscapeDataString(orderId)}");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return (false, null, err);

                var wallet = ParseWalletFromParent(root);
                string recoveryKey = GetStr(root, "recoveryKey");
                if (!string.IsNullOrWhiteSpace(recoveryKey))
                {
                    SettingsManager.Current.CloudRecoveryKey = recoveryKey.Trim().ToUpperInvariant();
                    SettingsManager.SaveSettings();
                }
                if (wallet != null) UpdateFromSnapshot(wallet);

                return (true, new CnOrderPollResult
                {
                    OrderId = GetStr(root, "orderId") ?? orderId,
                    Status = GetStr(root, "status") ?? "pending",
                    RecoveryKey = recoveryKey,
                    Wallet = wallet
                }, null);
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public static async Task<MsStoreRedeemResult> RedeemMsStoreAsync(
            string collectionsId,
            string productId,
            CancellationToken ct = default)
        {
            try
            {
                var config = SettingsManager.Current;
                using var req = CreateCloudRequest(HttpMethod.Post, "/v1/billing/msstore/redeem");
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new
                    {
                        collectionsId,
                        productId,
                        deviceId = config.DeviceId,
                        recoveryKey = string.IsNullOrWhiteSpace(config.CloudRecoveryKey) ? null : config.CloudRecoveryKey
                    }),
                    Encoding.UTF8,
                    "application/json");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return new MsStoreRedeemResult { Success = false, ErrorMessage = err };

                var wallet = ParseWalletFromParent(root);
                string recoveryKey = GetStr(root, "recoveryKey");
                if (!string.IsNullOrWhiteSpace(recoveryKey))
                {
                    config.CloudRecoveryKey = recoveryKey.Trim().ToUpperInvariant();
                    SettingsManager.SaveSettings();
                }
                if (wallet != null) UpdateFromSnapshot(wallet);

                return new MsStoreRedeemResult
                {
                    Success = true,
                    CreditedChars = GetInt(root, "creditedChars"),
                    RecoveryKey = recoveryKey,
                    Wallet = wallet
                };
            }
            catch (Exception ex)
            {
                return new MsStoreRedeemResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        public static async Task<MsStoreRedeemResult> RestoreMsStoreAsync(
            string collectionsId,
            CancellationToken ct = default)
        {
            try
            {
                var config = SettingsManager.Current;
                using var req = CreateCloudRequest(HttpMethod.Post, "/v1/billing/msstore/restore");
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { collectionsId, deviceId = config.DeviceId }),
                    Encoding.UTF8,
                    "application/json");
                var (ok, root, err) = await SendJsonAsync(req, ct);
                if (!ok) return new MsStoreRedeemResult { Success = false, ErrorMessage = err };

                var wallet = ParseWalletFromParent(root);
                string recoveryKey = GetStr(root, "recoveryKey");
                if (!string.IsNullOrWhiteSpace(recoveryKey))
                {
                    config.CloudRecoveryKey = recoveryKey.Trim().ToUpperInvariant();
                    SettingsManager.SaveSettings();
                }
                if (wallet != null) UpdateFromSnapshot(wallet);

                return new MsStoreRedeemResult
                {
                    Success = wallet != null,
                    CreditedChars = GetInt(root, "creditedChars"),
                    RecoveryKey = recoveryKey,
                    Wallet = wallet
                };
            }
            catch (Exception ex)
            {
                return new MsStoreRedeemResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        public static WalletSnapshotDto ParseWalletFromParent(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("wallet", out var w) ||
                w.ValueKind != JsonValueKind.Object)
                return null;

            return new WalletSnapshotDto
            {
                WalletId = GetStr(w, "walletId") ?? string.Empty,
                Tier = GetStr(w, "tier") ?? "trial",
                Region = GetStr(w, "region") ?? "global",
                RegionLocked = w.TryGetProperty("regionLocked", out var rl) && rl.ValueKind == JsonValueKind.True,
                BalanceChars = GetInt(w, "balanceChars"),
                MaxCharsPerReq = GetInt(w, "maxCharsPerReq", 1000),
                RecoveryKeyHint = GetStr(w, "recoveryKeyHint"),
                BilledChars = w.TryGetProperty("billedChars", out var bc) && bc.ValueKind == JsonValueKind.Number ? bc.GetInt32() : null,
                RefineToken = GetStr(w, "refineToken"),
                RefineUsesRemaining = w.TryGetProperty("refineUsesRemaining", out var ru) && ru.ValueKind == JsonValueKind.Number ? ru.GetInt32() : null
            };
        }

        public static (string Code, string Message) ParseError(JsonElement root, int statusCode)
        {
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("error", out var errObj) &&
                errObj.ValueKind == JsonValueKind.Object)
            {
                return (
                    GetStr(errObj, "code") ?? $"HTTP_{statusCode}",
                    GetStr(errObj, "message") ?? $"Request failed (HTTP {statusCode})."
                );
            }
            return ($"HTTP_{statusCode}", GetStr(root, "message") ?? $"Request failed (HTTP {statusCode}).");
        }

        private static HttpRequestMessage CreateCloudRequest(HttpMethod method, string path)
        {
            var config = SettingsManager.Current;
            string baseUrl = string.IsNullOrWhiteSpace(config.CloudApiBaseUrl)
                ? SettingsManager.DefaultCloudApiBaseUrl
                : config.CloudApiBaseUrl.Trim().TrimEnd('/');

            var req = new HttpRequestMessage(method, $"{baseUrl}{path}");
            req.Headers.Add("X-Device-Id", config.DeviceId);
            req.Headers.Add("X-DoubleTake-Region", config.CloudRegion ?? "global");
            if (!string.IsNullOrWhiteSpace(config.CloudRecoveryKey))
            {
                req.Headers.Add("X-Recovery-Key", config.CloudRecoveryKey.Trim());
            }
            return req;
        }

        private static async Task<(bool Ok, JsonElement Root, string Error)> SendJsonAsync(
            HttpRequestMessage req,
            CancellationToken ct)
        {
            var resp = await Http.SendAsync(req, ct);
            string body = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            var root = doc.RootElement.Clone();
            if (!resp.IsSuccessStatusCode)
            {
                var (_, msg) = ParseError(root, (int)resp.StatusCode);
                return (false, root, msg);
            }
            return (true, root, null);
        }

        private static string GetStr(JsonElement elem, string prop)
        {
            return elem.ValueKind == JsonValueKind.Object &&
                   elem.TryGetProperty(prop, out var val) &&
                   val.ValueKind == JsonValueKind.String
                ? val.GetString()
                : null;
        }

        private static int GetInt(JsonElement elem, string prop, int fallback = 0)
        {
            return elem.ValueKind == JsonValueKind.Object &&
                   elem.TryGetProperty(prop, out var val) &&
                   val.ValueKind == JsonValueKind.Number
                ? val.GetInt32()
                : fallback;
        }
    }
}
