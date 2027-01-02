using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using QRCoder;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Streams;

namespace QuickTranslator
{
    public sealed partial class TopUpDialog : ContentDialog
    {
        private class PackListItem
        {
            public PackCatalogItemDto Raw { get; set; }
            public string Title => $"{Raw.StandardChars:N0} Fast MT chars";
            public string Subtitle => $"Up to {Raw.SmartLlmEquivalentChars:N0} Smart LLM chars · Never expires";
            public string DisplayPrice => Raw.DisplayPrice;
        }

        private readonly IntPtr _windowHandle;
        private readonly string _region;
        private CancellationTokenSource _pollCts;
        private List<PackListItem> _packs = new List<PackListItem>();
        private string _issuedRecoveryKey;

        public TopUpDialog(IntPtr windowHandle, string region)
        {
            this.InitializeComponent();
            _windowHandle = windowHandle;
            _region = string.Equals(region, "cn", StringComparison.OrdinalIgnoreCase) ? "cn" : "global";

            RegionSummaryText.Text = _region == "cn"
                ? "China Region (Youdao + Qwen) · Pay via WeChat Pay or Alipay QR. Characters never expire."
                : "Global Region (Google Cloud + Gemini) · 1-click Microsoft Store checkout. Characters never expire.";

            Loaded += TopUpDialog_Loaded;
        }

        private async void TopUpDialog_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCatalogAsync();
        }

        private async Task LoadCatalogAsync()
        {
            LoadingPanel.Visibility = Visibility.Visible;
            LoadingText.Text = "Loading character packs…";
            PackSelectionPanel.Visibility = Visibility.Collapsed;
            ErrorText.Visibility = Visibility.Collapsed;

            var (ok, packs, err) = await CloudWalletService.FetchCatalogAsync(_region);
            LoadingPanel.Visibility = Visibility.Collapsed;

            if (!ok || packs.Count == 0)
            {
                ErrorText.Text = err ?? "Unable to load character packs.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            _packs = packs.Select(p => new PackListItem { Raw = p }).ToList();
            PackListView.ItemsSource = _packs;
            PackListView.SelectedIndex = 0;
            PackSelectionPanel.Visibility = Visibility.Visible;

            if (_region == "cn")
            {
                CnChannelPanel.Visibility = Visibility.Visible;
                StartCheckoutButton.Content = "Generate QR Code";
                StartCheckoutButton.Visibility = Visibility.Visible;
                UnpackagedGlobalNotice.Visibility = Visibility.Collapsed;
            }
            else if (PackageIdentityHelper.IsPackaged())
            {
                CnChannelPanel.Visibility = Visibility.Collapsed;
                StartCheckoutButton.Content = "Buy with Microsoft Store";
                StartCheckoutButton.Visibility = Visibility.Visible;
                UnpackagedGlobalNotice.Visibility = Visibility.Collapsed;
            }
            else
            {
                CnChannelPanel.Visibility = Visibility.Collapsed;
                StartCheckoutButton.Visibility = Visibility.Collapsed;
                UnpackagedGlobalNotice.Visibility = Visibility.Visible;
            }
        }

        private void PackListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            StartCheckoutButton.IsEnabled = PackListView.SelectedItem is PackListItem;
        }

        private async void StartCheckoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (PackListView.SelectedItem is not PackListItem selected) return;
            ErrorText.Visibility = Visibility.Collapsed;

            if (_region == "cn")
            {
                await StartCnQrFlowAsync(selected.Raw);
            }
            else
            {
                await StartGlobalMsStoreFlowAsync(selected.Raw);
            }
        }

        private async Task StartCnQrFlowAsync(PackCatalogItemDto pack)
        {
            CancelPolling();
            string channel = AlipayRadio.IsChecked == true ? "alipay_qr" : "wechat_qr";
            string channelLabel = channel == "alipay_qr" ? "Alipay" : "WeChat Pay";

            StartCheckoutButton.IsEnabled = false;
            LoadingPanel.Visibility = Visibility.Visible;
            LoadingText.Text = $"Creating {channelLabel} QR code…";
            RegenerateQrButton.Visibility = Visibility.Collapsed;

            var (ok, order, err) = await CloudWalletService.CreateCnOrderAsync(pack.PackId, channel);
            LoadingPanel.Visibility = Visibility.Collapsed;
            StartCheckoutButton.IsEnabled = true;

            if (!ok || order == null)
            {
                ErrorText.Text = err ?? "Unable to create payment order.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            PackSelectionPanel.Visibility = Visibility.Collapsed;
            QrPanel.Visibility = Visibility.Visible;
            QrHeaderText.Text = $"Scan with {channelLabel} · {pack.DisplayPrice} ({pack.StandardChars:N0} chars)";
            QrStatusText.Text = "Waiting for payment confirmation…";
            QrPollingRing.IsActive = true;

            await RenderQrBitmapAsync(order.QrCodeUrl);

            _pollCts = new CancellationTokenSource();
            _ = PollCnOrderLoopAsync(order.OrderId, _pollCts.Token);
        }

        private async Task RenderQrBitmapAsync(string qrPayload)
        {
            using var generator = new QRCodeGenerator();
            using var qrData = generator.CreateQrCode(qrPayload, QRCodeGenerator.ECCLevel.M);
            var pngRenderer = new PngByteQRCode(qrData);
            byte[] pngBytes = pngRenderer.GetGraphic(8);

            using var stream = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
            {
                writer.WriteBytes(pngBytes);
                await writer.StoreAsync();
                await writer.FlushAsync();
            }
            stream.Seek(0);

            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(stream);
            QrImage.Source = bitmap;
        }

        private async Task PollCnOrderLoopAsync(string orderId, CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(2000, ct);
                    var (ok, poll, _) = await CloudWalletService.PollCnOrderAsync(orderId, ct);
                    if (!ok || poll == null) continue;

                    if (string.Equals(poll.Status, "paid", StringComparison.OrdinalIgnoreCase))
                    {
                        QrPollingRing.IsActive = false;
                        QrPanel.Visibility = Visibility.Collapsed;
                        ShowSuccessState(poll.Wallet, poll.RecoveryKey);
                        return;
                    }

                    if (string.Equals(poll.Status, "expired", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(poll.Status, "failed", StringComparison.OrdinalIgnoreCase))
                    {
                        QrPollingRing.IsActive = false;
                        QrStatusText.Text = "QR code expired. Generate a new one to continue.";
                        RegenerateQrButton.Visibility = Visibility.Visible;
                        return;
                    }
                }
            }
            catch (OperationCanceledException) { }
        }

        private async Task StartGlobalMsStoreFlowAsync(PackCatalogItemDto pack)
        {
            StartCheckoutButton.IsEnabled = false;
            LoadingPanel.Visibility = Visibility.Visible;
            LoadingText.Text = "Completing Microsoft Store checkout…";

            var result = await MsStoreIapService.PurchaseAndRedeemAsync(_windowHandle, pack.MsStoreProductId);
            LoadingPanel.Visibility = Visibility.Collapsed;
            StartCheckoutButton.IsEnabled = true;

            if (!result.Success)
            {
                ErrorText.Text = result.ErrorMessage ?? "Microsoft Store purchase did not complete.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            PackSelectionPanel.Visibility = Visibility.Collapsed;
            ShowSuccessState(result.Wallet, result.RecoveryKey);
        }

        private void ShowSuccessState(WalletSnapshotDto wallet, string issuedRecoveryKey)
        {
            SuccessPanel.Visibility = Visibility.Visible;
            SuccessBalanceText.Text = wallet != null
                ? $"Updated balance: {wallet.BalanceChars:N0} Fast MT chars (up to {wallet.BalanceChars * 5L:N0} Smart LLM chars)."
                : "Your character balance has been updated.";

            if (!string.IsNullOrWhiteSpace(issuedRecoveryKey))
            {
                _issuedRecoveryKey = issuedRecoveryKey;
                IssuedRecoveryKeyText.Text = issuedRecoveryKey;
                RecoveryKeyBox.Visibility = Visibility.Visible;
            }
        }

        private void CopyRecoveryKeyButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_issuedRecoveryKey)) return;
            var pkg = new DataPackage();
            pkg.SetText(_issuedRecoveryKey);
            Clipboard.SetContent(pkg);
            CopyRecoveryKeyButton.Content = "✓ Copied";
        }

        private void TopUpDialog_Closing(ContentDialog sender, ContentDialogClosingEventArgs args)
        {
            CancelPolling();
        }

        private void CancelPolling()
        {
            try
            {
                _pollCts?.Cancel();
                _pollCts?.Dispose();
                _pollCts = null;
            }
            catch { }
        }
    }
}
