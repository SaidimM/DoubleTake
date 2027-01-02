using System;
using System.Threading;
using System.Threading.Tasks;
using Windows.Services.Store;

namespace QuickTranslator
{
    public static class MsStoreIapService
    {
        public static async Task<MsStoreRedeemResult> PurchaseAndRedeemAsync(
            IntPtr windowHandle,
            string storeProductId,
            CancellationToken ct = default)
        {
            if (!PackageIdentityHelper.IsPackaged())
            {
                return new MsStoreRedeemResult
                {
                    Success = false,
                    ErrorMessage = "Microsoft Store checkout requires the Microsoft Store build of DoubleTake."
                };
            }

            if (string.IsNullOrWhiteSpace(storeProductId))
            {
                return new MsStoreRedeemResult
                {
                    Success = false,
                    ErrorMessage = "Store product SKU is missing."
                };
            }

            try
            {
                StoreContext context = StoreContext.GetDefault();
                if (windowHandle != IntPtr.Zero)
                {
                    WinRT.Interop.InitializeWithWindow.Initialize(context, windowHandle);
                }

                StorePurchaseResult purchase = await context.RequestPurchaseAsync(storeProductId);
                if (purchase.Status == StorePurchaseStatus.NotPurchased)
                {
                    return new MsStoreRedeemResult
                    {
                        Success = false,
                        ErrorMessage = "Purchase was cancelled."
                    };
                }

                if (purchase.Status != StorePurchaseStatus.Succeeded &&
                    purchase.Status != StorePurchaseStatus.AlreadyPurchased)
                {
                    return new MsStoreRedeemResult
                    {
                        Success = false,
                        ErrorMessage = $"Microsoft Store purchase failed ({purchase.Status})."
                    };
                }

                string publisherUserId = SettingsManager.Current.DeviceId ?? Guid.NewGuid().ToString("N");
                string collectionsId = await context.GetCustomerCollectionsIdAsync(string.Empty, publisherUserId);
                if (string.IsNullOrWhiteSpace(collectionsId))
                {
                    return new MsStoreRedeemResult
                    {
                        Success = false,
                        ErrorMessage = "Unable to acquire Microsoft Store Collections ID. Please sign into the Microsoft Store and click Sync / Restore."
                    };
                }

                return await CloudWalletService.RedeemMsStoreAsync(collectionsId, storeProductId, ct);
            }
            catch (Exception ex)
            {
                return new MsStoreRedeemResult
                {
                    Success = false,
                    ErrorMessage = $"Store checkout error: {ex.Message}"
                };
            }
        }

        public static async Task<MsStoreRedeemResult> RestoreAndSyncAsync(
            IntPtr windowHandle,
            CancellationToken ct = default)
        {
            if (!PackageIdentityHelper.IsPackaged())
            {
                return new MsStoreRedeemResult { Success = false };
            }

            try
            {
                StoreContext context = StoreContext.GetDefault();
                if (windowHandle != IntPtr.Zero)
                {
                    WinRT.Interop.InitializeWithWindow.Initialize(context, windowHandle);
                }

                string publisherUserId = SettingsManager.Current.DeviceId ?? Guid.NewGuid().ToString("N");
                string collectionsId = await context.GetCustomerCollectionsIdAsync(string.Empty, publisherUserId);
                if (string.IsNullOrWhiteSpace(collectionsId))
                {
                    return new MsStoreRedeemResult { Success = false };
                }

                return await CloudWalletService.RestoreMsStoreAsync(collectionsId, ct);
            }
            catch (Exception ex)
            {
                return new MsStoreRedeemResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }
    }
}
