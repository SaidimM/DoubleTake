using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI;

namespace QuickTranslator
{
    public class HistoryGroup
    {
        public string Header { get; set; }
        public int Count => Items?.Count ?? 0;
        public string CountBadge => $"{Count} {(Count == 1 ? "item" : "items")}";
        public List<HistoryEntry> Items { get; set; } = new List<HistoryEntry>();
    }

    public sealed partial class MainWindow : Window
    {
        private readonly TranslationService _translator;
        private QuickPopup _popup;
        private bool _isInitializing = true;
        private ObservableCollection<ExcludedAppDisplayItem> _blacklistDisplayItems = new ObservableCollection<ExcludedAppDisplayItem>();

        public MainWindow()
        {
            this.InitializeComponent();
            _translator = new TranslationService();
            this.SystemBackdrop = new MicaBackdrop();
            this.ExtendsContentIntoTitleBar = true;
            this.AppWindow.SetIcon("Assets\\app.ico");

            // Setup minimize to tray on closing
            this.AppWindow.Closing += (s, e) =>
            {
                if (MinimizeToTrayToggle.IsOn)
                {
                    e.Cancel = true;
                    this.AppWindow.Hide();
                }
            };

            LoadSettingsIntoUI();
            RefreshHistoryView();
        }

        public void ShowAndActivate()
        {
            this.AppWindow.Show();
            this.Activate();
        }

        public void PopulateAndShowWorkspace(string source, string target, string targetLang)
        {
            foreach (var item in NavView.MenuItems)
            {
                if (item is NavigationViewItem navItem && navItem.Tag as string == "Translate")
                {
                    NavView.SelectedItem = navItem;
                    break;
                }
            }
            TranslateView.Visibility = Visibility.Visible;
            HistoryView.Visibility = Visibility.Collapsed;
            SettingsView.Visibility = Visibility.Collapsed;

            SourceTextBox.Text = source ?? string.Empty;
            TargetTextBox.Text = target ?? string.Empty;

            if (!string.IsNullOrEmpty(targetLang))
            {
                for (int i = 0; i < TargetLangCombo.Items.Count; i++)
                {
                    if (TargetLangCombo.Items[i] is ComboBoxItem item && item.Tag as string == targetLang)
                    {
                        TargetLangCombo.SelectedIndex = i;
                        break;
                    }
                }
            }

            ShowAndActivate();
        }

        public void NavigateToHistory()
        {
            foreach (var item in NavView.MenuItems)
            {
                if (item is NavigationViewItem navItem && navItem.Tag as string == "History")
                {
                    NavView.SelectedItem = navItem;
                    break;
                }
            }
            TranslateView.Visibility = Visibility.Collapsed;
            SettingsView.Visibility = Visibility.Collapsed;
            HistoryView.Visibility = Visibility.Visible;
            RefreshHistoryView();
        }

        private async void LoadSettingsIntoUI()
        {
            var config = SettingsManager.Current;

            // Engine Selector
            for (int i = 0; i < EngineSelectorCombo.Items.Count; i++)
            {
                if (EngineSelectorCombo.Items[i] is ComboBoxItem item && item.Tag as string == config.ActiveEngine)
                {
                    EngineSelectorCombo.SelectedIndex = i;
                    break;
                }
            }
            ActiveEngineTag.Text = $"{config.ActiveEngine} Engine";

            // Hydrate DoubleTake Cloud & Custom LLM Inputs
            SelectComboByTag(CloudModeCombo, config.CloudMode ?? "fast");
            SelectComboByTag(CloudRegionCombo, string.IsNullOrWhiteSpace(config.CloudRegion) ? PackageIdentityHelper.DetectDefaultCloudRegion() : config.CloudRegion);
            CloudRecoveryKeyInput.Text = config.CloudRecoveryKey ?? string.Empty;
            CloudApiBaseUrlInput.Text = string.IsNullOrWhiteSpace(config.CloudApiBaseUrl)
                ? SettingsManager.DefaultCloudApiBaseUrl
                : config.CloudApiBaseUrl;
            RestorePurchasesButton.Visibility = PackageIdentityHelper.IsPackaged() &&
                string.Equals(config.CloudRegion, "global", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;
            CloudWalletService.WalletUpdated += OnCloudWalletUpdated;

            CustomLlmBaseUrlInput.Text = config.CustomLlmBaseUrl ?? "https://api.openai.com/v1";
            CustomLlmModelInput.Text = config.CustomLlmModel ?? "gpt-4o-mini";
            CustomLlmApiKeyInput.Password = config.CustomLlmApiKey ?? string.Empty;

            // Hydrate Key Inputs
            DeepLApiKeyInput.Password = config.DeepLApiKey ?? string.Empty;
            if (config.DeepLIsPro) DeepLProRadio.IsChecked = true; else DeepLFreeRadio.IsChecked = true;

            BaiduAppIdInput.Text = config.BaiduAppId ?? string.Empty;
            BaiduSecretKeyInput.Password = config.BaiduSecretKey ?? string.Empty;

            PapagoClientIdInput.Text = config.PapagoClientId ?? string.Empty;
            PapagoClientSecretInput.Password = config.PapagoClientSecret ?? string.Empty;

            YandexApiKeyInput.Password = config.YandexApiKey ?? string.Empty;

            YoudaoAppKeyInput.Text = config.YoudaoAppKey ?? string.Empty;
            YoudaoAppSecretInput.Password = config.YoudaoAppSecret ?? string.Empty;

            AutoFallbackToggle.IsOn = config.AutoFallback;
            SpeedSlider.Value = config.SpeedWindowMs;
            if (SpeedValueText != null) SpeedValueText.Text = $"{config.SpeedWindowMs} ms";
            SmartBiDirectionalToggle.IsOn = config.SmartBiDirectional;
            FullscreenExclusionToggle.IsOn = config.DisableInFullscreen;

            // Startup state
            bool isStartup = await StartupService.IsStartupEnabledAsync();
            StartupToggle.IsOn = isStartup;

            SaveHistoryToggle.IsOn = config.SaveHistoryAcrossSessions;

            // Blacklist
            await RefreshBlacklistDisplayAsync();

            PopulateWorkspaceTargetLanguages(config.DefaultTargetLang);
            PopulateLanguageCombo(DefaultTargetLangCombo, config.DefaultTargetLang);
            PopulateLanguageCombo(SecondaryTargetLangCombo, config.SecondaryTargetLang);
            SecondaryTargetLangCombo.IsEnabled = config.SmartBiDirectional;

            UpdateEngineDrawer(config.ActiveEngine);
            UpdateProviderStatusBadge(config.ActiveEngine);

            _isInitializing = false;

            if (config.ActiveEngine == "DoubleTake")
            {
                _ = RefreshCloudWalletAsync();
                if (PackageIdentityHelper.IsPackaged() &&
                    string.Equals(config.CloudRegion, "global", StringComparison.OrdinalIgnoreCase))
                {
                    _ = TryStartupMsStoreRestoreAsync();
                }
            }
        }

        private static void SelectComboByTag(ComboBox combo, string tag)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i] is ComboBoxItem item &&
                    string.Equals(item.Tag as string, tag, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        private void OnCloudWalletUpdated(WalletSnapshotDto wallet)
        {
            DispatcherQueue.TryEnqueue(() => ApplyWalletSnapshotToUi(wallet));
        }

        private void ApplyWalletSnapshotToUi(WalletSnapshotDto wallet)
        {
            if (wallet == null) return;
            CloudWalletBalanceText.Text = wallet.FormatBalanceSummary();
            CloudWalletSubtext.Text = $"Up to {wallet.BalanceChars * 5L:N0} Smart LLM chars · Non-expiring · Zero-retention proxy.";

            _isInitializing = true;
            SelectComboByTag(CloudRegionCombo, wallet.Region);
            CloudRegionCombo.IsEnabled = !wallet.RegionLocked;
            _isInitializing = false;

            CloudRegionLockNote.Text = wallet.RegionLocked
                ? (wallet.Region == "cn"
                    ? "Locked to China (Youdao + Qwen)."
                    : "Locked to Global (Google Cloud + Gemini).")
                : "Switchable before your first paid pack.";

            RestorePurchasesButton.Visibility = PackageIdentityHelper.IsPackaged() && wallet.Region == "global"
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (!string.IsNullOrWhiteSpace(SettingsManager.Current.CloudRecoveryKey) &&
                string.IsNullOrWhiteSpace(CloudRecoveryKeyInput.Text))
            {
                _isInitializing = true;
                CloudRecoveryKeyInput.Text = SettingsManager.Current.CloudRecoveryKey;
                _isInitializing = false;
            }

            UpdateProviderStatusBadge(SettingsManager.Current.ActiveEngine);
        }

        private async Task RefreshCloudWalletAsync()
        {
            var (ok, wallet, _) = await CloudWalletService.FetchWalletAsync();
            if (ok && wallet != null)
            {
                ApplyWalletSnapshotToUi(wallet);
            }
        }

        private async Task TryStartupMsStoreRestoreAsync()
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var restored = await MsStoreIapService.RestoreAndSyncAsync(hwnd);
            if (restored.Success && restored.Wallet != null)
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    ApplyWalletSnapshotToUi(restored.Wallet);
                    if (restored.CreditedChars > 0)
                    {
                        RecoveryKeyStatusText.Text = $"✓ Previous Store purchase restored: +{restored.CreditedChars:N0} chars.";
                    }
                });
            }
        }

        public async void OpenSettingsAndTopUp()
        {
            ShowAndActivate();
            NavView.SelectedItem = NavView.SettingsItem;
            TranslateView.Visibility = Visibility.Collapsed;
            HistoryView.Visibility = Visibility.Collapsed;
            SettingsView.Visibility = Visibility.Visible;
            await ShowTopUpDialogAsync();
        }

        private async Task ShowTopUpDialogAsync()
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            string region = CloudWalletService.CurrentWallet?.Region ?? SettingsManager.Current.CloudRegion ?? "global";
            var dialog = new TopUpDialog(hwnd, region)
            {
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
            await RefreshCloudWalletAsync();
        }

        private void PopulateLanguageCombo(ComboBox combo, string selectedCode)
        {
            combo.Items.Clear();
            int selectedIndex = 0;
            for (int i = 0; i < SettingsManager.LanguageCatalog.Length; i++)
            {
                var (code, displayName) = SettingsManager.LanguageCatalog[i];
                combo.Items.Add(new ComboBoxItem { Content = displayName, Tag = code });
                if (code.Equals(selectedCode, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = i;
                }
            }
            combo.SelectedIndex = selectedIndex;
        }

        private void PopulateWorkspaceTargetLanguages(string selectCode = "zh-CN")
        {
            TargetLangCombo.Items.Clear();

            var recentList = SettingsManager.Current.RecentLanguages ?? new List<string>();
            int selectedIndex = 0;
            int currentIndex = 0;

            foreach (var code in recentList)
            {
                var match = SettingsManager.LanguageCatalog.FirstOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
                string name = match.DisplayName ?? code;

                var item = new ComboBoxItem
                {
                    Content = name,
                    Tag = code
                };

                if (code.Equals(selectCode, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = currentIndex;
                }

                TargetLangCombo.Items.Add(item);
                currentIndex++;
            }

            TargetLangCombo.SelectedIndex = selectedIndex;
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.IsSettingsSelected)
            {
                TranslateView.Visibility = Visibility.Collapsed;
                HistoryView.Visibility = Visibility.Collapsed;
                SettingsView.Visibility = Visibility.Visible;
                return;
            }

            var item = args.SelectedItem as NavigationViewItem;
            if (item == null) return;

            string tag = item.Tag as string;
            TranslateView.Visibility = tag == "Translate" ? Visibility.Visible : Visibility.Collapsed;
            HistoryView.Visibility = tag == "History" ? Visibility.Visible : Visibility.Collapsed;
            SettingsView.Visibility = Visibility.Collapsed;

            if (tag == "History")
            {
                RefreshHistoryView();
            }
        }

        // ── History Screen Logic ─────────────────────────────────────────────
        private void RefreshHistoryView(string query = null)
        {
            var items = string.IsNullOrWhiteSpace(query) ? HistoryService.GetAll() : HistoryService.Search(query);

            if (items == null || items.Count == 0)
            {
                EmptyHistoryState.Visibility = Visibility.Visible;
                HistoryScrollViewer.Visibility = Visibility.Collapsed;
                HistoryGroupedItemsControl.ItemsSource = null;
                return;
            }

            EmptyHistoryState.Visibility = Visibility.Collapsed;
            HistoryScrollViewer.Visibility = Visibility.Visible;

            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            var thisWeekStart = today.AddDays(-7);
            var thisMonthStart = today.AddDays(-30);

            var todayItems = new List<HistoryEntry>();
            var yesterdayItems = new List<HistoryEntry>();
            var thisWeekItems = new List<HistoryEntry>();
            var thisMonthItems = new List<HistoryEntry>();
            var olderItems = new List<HistoryEntry>();

            foreach (var item in items)
            {
                var itemDate = item.Timestamp.Date;
                if (itemDate >= today)
                {
                    todayItems.Add(item);
                }
                else if (itemDate >= yesterday)
                {
                    yesterdayItems.Add(item);
                }
                else if (itemDate >= thisWeekStart)
                {
                    thisWeekItems.Add(item);
                }
                else if (itemDate >= thisMonthStart)
                {
                    thisMonthItems.Add(item);
                }
                else
                {
                    olderItems.Add(item);
                }
            }

            var groups = new List<HistoryGroup>();
            if (todayItems.Count > 0) groups.Add(new HistoryGroup { Header = "Today", Items = todayItems });
            if (yesterdayItems.Count > 0) groups.Add(new HistoryGroup { Header = "Yesterday", Items = yesterdayItems });
            if (thisWeekItems.Count > 0) groups.Add(new HistoryGroup { Header = "Earlier this Week", Items = thisWeekItems });
            if (thisMonthItems.Count > 0) groups.Add(new HistoryGroup { Header = "Earlier this Month", Items = thisMonthItems });
            if (olderItems.Count > 0) groups.Add(new HistoryGroup { Header = "Older", Items = olderItems });

            HistoryGroupedItemsControl.ItemsSource = groups;
        }

        private void HistorySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshHistoryView(HistorySearchBox.Text);
        }

        private void HistoryToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            if (sender is HyperlinkButton btn && btn.Tag is HistoryEntry entry)
            {
                entry.IsExpanded = !entry.IsExpanded;
            }
        }

        private void HistoryCopy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string text)
            {
                var pkg = new DataPackage();
                pkg.SetText(text);
                Clipboard.SetContent(pkg);
            }
        }

        private void HistoryDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string id)
            {
                HistoryService.DeleteEntry(id);
                RefreshHistoryView(HistorySearchBox.Text);
            }
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            HistoryService.ClearAll();
            RefreshHistoryView();
        }

        private void ExportCsvButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string csv = HistoryService.ExportToCsv();
                string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                string file = Path.Combine(downloads, $"DoubleTake_History_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
                File.WriteAllText(file, csv, System.Text.Encoding.UTF8);

                HistoryInfoBar.Title = "CSV Exported Successfully!";
                HistoryInfoBar.Message = $"Saved to: {file}";
                HistoryInfoBar.IsOpen = true;
            }
            catch (Exception ex)
            {
                HistoryInfoBar.Title = "Export Failed";
                HistoryInfoBar.Message = ex.Message;
                HistoryInfoBar.Severity = InfoBarSeverity.Error;
                HistoryInfoBar.IsOpen = true;
            }
        }

        private void ExportMdButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string md = HistoryService.ExportToMarkdown();
                string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                string file = Path.Combine(downloads, $"DoubleTake_History_{DateTime.Now:yyyyMMdd_HHmmss}.md");
                File.WriteAllText(file, md, System.Text.Encoding.UTF8);

                HistoryInfoBar.Title = "Markdown Exported Successfully!";
                HistoryInfoBar.Message = $"Saved to: {file}";
                HistoryInfoBar.IsOpen = true;
            }
            catch (Exception ex)
            {
                HistoryInfoBar.Title = "Export Failed";
                HistoryInfoBar.Message = ex.Message;
                HistoryInfoBar.Severity = InfoBarSeverity.Error;
                HistoryInfoBar.IsOpen = true;
            }
        }

        // ── Blacklist / Exclusion Logic ──────────────────────────────────────
        private async Task RefreshBlacklistDisplayAsync()
        {
            try
            {
                var configList = (SettingsManager.Current.ExcludedProcesses ?? new List<string>()).ToList();
                _blacklistDisplayItems.Clear();

                foreach (var exe in configList)
                {
                    var item = await QuickTranslator.AppDiscoveryService.ResolveExcludedAppItemAsync(exe);
                    _blacklistDisplayItems.Add(item);
                }

                BlacklistItemsControl.ItemsSource = _blacklistDisplayItems;
                BlacklistEmptyState.Visibility = _blacklistDisplayItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                if (ManageExclusionsButtonText != null)
                {
                    ManageExclusionsButtonText.Text = _blacklistDisplayItems.Count > 0
                        ? $"Manage Exclusions ({_blacklistDisplayItems.Count})"
                        : "Exclude Applications…";
                }
            }
            catch { }
        }

        private async void PickInstalledAppsButton_Click(object sender, RoutedEventArgs e)
        {
            var currentList = SettingsManager.Current.ExcludedProcesses ?? new List<string>();
            var dialog = new QuickTranslator.Views.AppPickerDialog(currentList);
            dialog.XamlRoot = this.Content.XamlRoot;
            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary && dialog.SelectedProcessExes != null)
            {
                SettingsManager.Current.ExcludedProcesses = dialog.SelectedProcessExes;
                SettingsManager.SaveSettings();
                await RefreshBlacklistDisplayAsync();
            }
        }

        private void FullscreenExclusionToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitializing)
            {
                SettingsManager.Current.DisableInFullscreen = FullscreenExclusionToggle.IsOn;
                SettingsManager.SaveSettings();
            }
        }

        private void SmartBiDirectionalToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (SecondaryTargetLangCombo != null)
            {
                SecondaryTargetLangCombo.IsEnabled = SmartBiDirectionalToggle.IsOn;
            }
            if (!_isInitializing)
            {
                SettingsManager.Current.SmartBiDirectional = SmartBiDirectionalToggle.IsOn;
                SettingsManager.SaveSettings();
            }
        }

        private void DefaultTargetLangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (DefaultTargetLangCombo.SelectedItem is ComboBoxItem item && item.Tag is string code)
            {
                SettingsManager.Current.DefaultTargetLang = code;
                SettingsManager.SaveSettings();
                PopulateWorkspaceTargetLanguages(code);
            }
        }

        private void SecondaryTargetLangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (SecondaryTargetLangCombo.SelectedItem is ComboBoxItem item && item.Tag is string code)
            {
                SettingsManager.Current.SecondaryTargetLang = code;
                SettingsManager.SaveSettings();
            }
        }

        private async void StartupToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitializing)
            {
                bool success = await StartupService.SetStartupAsync(StartupToggle.IsOn);
                SettingsManager.Current.LaunchAtStartup = StartupToggle.IsOn;
                SettingsManager.SaveSettings();
            }
        }

        // ── Provider Drawer Logic ────────────────────────────────────────────
        private void EngineSelectorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (EngineSelectorCombo.SelectedItem is ComboBoxItem item && item.Tag is string engine)
            {
                UpdateEngineDrawer(engine);
                UpdateProviderStatusBadge(engine);

                if (!_isInitializing)
                {
                    SettingsManager.Current.ActiveEngine = engine;
                    SettingsManager.SaveSettings();
                    ActiveEngineTag.Text = $"{engine} Engine";
                }
            }
        }

        private void UpdateEngineDrawer(string engine)
        {
            DoubleTakeConfigPanel.Visibility = engine == "DoubleTake" ? Visibility.Visible : Visibility.Collapsed;
            CustomLlmConfigPanel.Visibility  = engine == "CustomLLM"  ? Visibility.Visible : Visibility.Collapsed;
            DeepLConfigPanel.Visibility      = engine == "DeepL"      ? Visibility.Visible : Visibility.Collapsed;
            BaiduConfigPanel.Visibility      = engine == "Baidu"      ? Visibility.Visible : Visibility.Collapsed;
            PapagoConfigPanel.Visibility     = engine == "Papago"     ? Visibility.Visible : Visibility.Collapsed;
            YandexConfigPanel.Visibility     = engine == "Yandex"     ? Visibility.Visible : Visibility.Collapsed;
            YoudaoConfigPanel.Visibility     = engine == "Youdao"     ? Visibility.Visible : Visibility.Collapsed;

            TestResultStatusText.Text = "Click Test Connection to verify credentials & check latency.";
        }

        private void UpdateProviderStatusBadge(string engine)
        {
            var config = SettingsManager.Current;
            bool isCloud = engine == "DoubleTake";
            var wallet = CloudWalletService.CurrentWallet;
            bool isPaid = isCloud && (wallet?.Tier == "paid" || !string.IsNullOrWhiteSpace(config.CloudRecoveryKey));
            bool hasKey = engine switch
            {
                "CustomLLM" => !string.IsNullOrWhiteSpace(config.CustomLlmBaseUrl) && !string.IsNullOrWhiteSpace(config.CustomLlmModel),
                "DeepL"     => !string.IsNullOrWhiteSpace(config.DeepLApiKey),
                "Baidu"     => !string.IsNullOrWhiteSpace(config.BaiduAppId) && !string.IsNullOrWhiteSpace(config.BaiduSecretKey),
                "Papago"    => !string.IsNullOrWhiteSpace(config.PapagoClientId) && !string.IsNullOrWhiteSpace(config.PapagoClientSecret),
                "Yandex"    => !string.IsNullOrWhiteSpace(config.YandexApiKey),
                "Youdao"    => !string.IsNullOrWhiteSpace(config.YoudaoAppKey) && !string.IsNullOrWhiteSpace(config.YoudaoAppSecret),
                _ => false
            };

            if (isPaid)
            {
                ProviderStatusBadge.Background = new SolidColorBrush(Color.FromArgb(0x1A, 0x4A, 0xDE, 0x80));
                ProviderStatusBadgeText.Text = wallet != null ? $"✓ {wallet.BalanceChars:N0} chars" : "✓ Prepaid Pack";
                ProviderStatusBadgeText.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x4A, 0xDE, 0x80));
            }
            else if (isCloud)
            {
                ProviderStatusBadge.Background = new SolidColorBrush(Color.FromArgb(0x1A, 0x4A, 0xDE, 0x80));
                ProviderStatusBadgeText.Text = wallet != null ? $"✓ Trial ({wallet.BalanceChars:N0} chars)" : "✓ Welcome Trial";
                ProviderStatusBadgeText.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x4A, 0xDE, 0x80));
            }
            else if (hasKey)
            {
                ProviderStatusBadge.Background = new SolidColorBrush(Color.FromArgb(0x1A, 0x38, 0xBD, 0xF8));
                ProviderStatusBadgeText.Text = "✓ BYOK Configured";
                ProviderStatusBadgeText.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x38, 0xBD, 0xF8));
            }
            else
            {
                ProviderStatusBadge.Background = new SolidColorBrush(Color.FromArgb(0x1A, 0xF5, 0x9E, 0x0B));
                ProviderStatusBadgeText.Text = "⚠️ Keys Required";
                ProviderStatusBadgeText.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xF5, 0x9E, 0x0B));
            }
        }

        private void CloudModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitializing && CloudModeCombo.SelectedItem is ComboBoxItem item && item.Tag is string mode)
            {
                SettingsManager.Current.CloudMode = mode;
                SettingsManager.SaveSettings();
            }
        }

        private async void CloudRegionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing || CloudRegionCombo.SelectedItem is not ComboBoxItem item || item.Tag is not string region)
                return;

            var (ok, wallet, err) = await CloudWalletService.SwitchRegionAsync(region);
            if (ok && wallet != null)
            {
                ApplyWalletSnapshotToUi(wallet);
            }
            else
            {
                RecoveryKeyStatusText.Text = $"✕ {err ?? "Unable to switch region."}";
                await RefreshCloudWalletAsync();
            }
        }

        private async void TopUpButton_Click(object sender, RoutedEventArgs e)
        {
            await ShowTopUpDialogAsync();
        }

        private async void RestorePurchasesButton_Click(object sender, RoutedEventArgs e)
        {
            RestorePurchasesButton.IsEnabled = false;
            RecoveryKeyStatusText.Text = "Syncing Microsoft Store purchases…";
            try
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
                var result = await MsStoreIapService.RestoreAndSyncAsync(hwnd);
                if (result.Success && result.Wallet != null)
                {
                    ApplyWalletSnapshotToUi(result.Wallet);
                    RecoveryKeyStatusText.Text = result.CreditedChars > 0
                        ? $"✓ Restored +{result.CreditedChars:N0} chars from Microsoft Store."
                        : "✓ Wallet synced with Microsoft Store.";
                }
                else
                {
                    RecoveryKeyStatusText.Text = result.ErrorMessage ?? "No previous Store wallet found for this Microsoft account.";
                }
            }
            finally
            {
                RestorePurchasesButton.IsEnabled = true;
            }
        }

        private void CopyRecoveryKeySettingsButton_Click(object sender, RoutedEventArgs e)
        {
            string key = CloudRecoveryKeyInput.Text?.Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                RecoveryKeyStatusText.Text = "No Recovery Key yet. One is generated automatically on your first pack purchase.";
                return;
            }
            var pkg = new DataPackage();
            pkg.SetText(key);
            Clipboard.SetContent(pkg);
            RecoveryKeyStatusText.Text = "✓ Recovery Key copied to clipboard.";
        }

        private async void AttachRecoveryKeyButton_Click(object sender, RoutedEventArgs e)
        {
            SyncKeysToConfig();
            SettingsManager.SaveSettings();

            AttachRecoveryKeyButton.IsEnabled = false;
            RecoveryKeyStatusText.Text = "Attaching Recovery Key…";

            try
            {
                var (ok, wallet, err) = await CloudWalletService.AttachRecoveryKeyAsync(CloudRecoveryKeyInput.Text);
                if (ok && wallet != null)
                {
                    ApplyWalletSnapshotToUi(wallet);
                    RecoveryKeyStatusText.Text = $"✓ Wallet attached ({wallet.BalanceChars:N0} chars · {wallet.Region.ToUpperInvariant()}).";
                }
                else
                {
                    RecoveryKeyStatusText.Text = $"✕ {err ?? "Recovery Key not recognized."}";
                }
            }
            catch (Exception ex)
            {
                RecoveryKeyStatusText.Text = $"✕ {ex.Message}";
            }
            finally
            {
                AttachRecoveryKeyButton.IsEnabled = true;
            }
        }

        private void OnKeyInputChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            SyncKeysToConfig();
            SettingsManager.SaveSettings();
            string engine = (EngineSelectorCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "DoubleTake";
            UpdateProviderStatusBadge(engine);
        }

        private void SyncKeysToConfig()
        {
            var config = SettingsManager.Current;
            config.CloudRecoveryKey = CloudRecoveryKeyInput.Text?.Trim();
            config.CloudApiBaseUrl = string.IsNullOrWhiteSpace(CloudApiBaseUrlInput.Text)
                ? SettingsManager.DefaultCloudApiBaseUrl
                : CloudApiBaseUrlInput.Text.Trim();

            config.CustomLlmBaseUrl = CustomLlmBaseUrlInput.Text?.Trim();
            config.CustomLlmModel = CustomLlmModelInput.Text?.Trim();
            config.CustomLlmApiKey = CustomLlmApiKeyInput.Password?.Trim();

            config.DeepLApiKey = DeepLApiKeyInput.Password?.Trim();
            config.DeepLIsPro = DeepLProRadio.IsChecked == true;

            config.BaiduAppId = BaiduAppIdInput.Text?.Trim();
            config.BaiduSecretKey = BaiduSecretKeyInput.Password?.Trim();

            config.PapagoClientId = PapagoClientIdInput.Text?.Trim();
            config.PapagoClientSecret = PapagoClientSecretInput.Password?.Trim();

            config.YandexApiKey = YandexApiKeyInput.Password?.Trim();

            config.YoudaoAppKey = YoudaoAppKeyInput.Text?.Trim();
            config.YoudaoAppSecret = YoudaoAppSecretInput.Password?.Trim();
        }

        private void SaveKeysButton_Click(object sender, RoutedEventArgs e)
        {
            SyncKeysToConfig();
            SettingsManager.SaveSettings();
            string engine = (EngineSelectorCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "DoubleTake";
            UpdateProviderStatusBadge(engine);
            TestResultStatusText.Text = "✓ Credentials saved securely into Windows Credential Vault.";
        }

        private async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
        {
            SyncKeysToConfig();
            SettingsManager.SaveSettings();

            string engine = (EngineSelectorCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "DoubleTake";

            TestConnectionButton.IsEnabled = false;
            TestProgressRing.Visibility = Visibility.Visible;
            TestProgressRing.IsActive = true;
            TestResultStatusText.Text = $"Testing {engine} connection…";

            try
            {
                var result = await _translator.TestProviderAsync(engine);
                if (result.Success)
                {
                    TestResultStatusText.Text = $"✓ Connected ({result.LatencyMs}ms) · Output: \"{result.TranslatedText}\"";
                    if (result.Wallet != null)
                        ApplyWalletSnapshotToUi(result.Wallet);
                    UpdateProviderStatusBadge(engine);
                }
                else
                {
                    TestResultStatusText.Text = $"✕ Connection Failed: {result.ErrorMessage}";
                }
            }
            catch (Exception ex)
            {
                TestResultStatusText.Text = $"✕ Error: {ex.Message}";
            }
            finally
            {
                TestProgressRing.IsActive = false;
                TestProgressRing.Visibility = Visibility.Collapsed;
                TestConnectionButton.IsEnabled = true;
            }
        }

        private void DeepLRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (!_isInitializing)
            {
                SettingsManager.Current.DeepLIsPro = DeepLProRadio.IsChecked == true;
                SettingsManager.SaveSettings();
            }
        }

        private void AutoFallbackToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitializing)
            {
                SettingsManager.Current.AutoFallback = AutoFallbackToggle.IsOn;
                SettingsManager.SaveSettings();
            }
        }

        private void SpeedSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (SpeedValueText != null)
            {
                SpeedValueText.Text = $"{(int)e.NewValue} ms";
            }

            if (!_isInitializing)
            {
                SettingsManager.Current.SpeedWindowMs = (int)e.NewValue;
                SettingsManager.SaveSettings();
            }
        }

        private void SaveHistoryToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitializing)
            {
                SettingsManager.Current.SaveHistoryAcrossSessions = SaveHistoryToggle.IsOn;
                SettingsManager.SaveSettings();
            }
        }

        private async void SettingsClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            HistoryService.ClearAll();
            RefreshHistoryView();

            SettingsClearHistoryButton.IsEnabled = false;
            await Task.Delay(800);
            SettingsClearHistoryButton.IsEnabled = true;
        }

        // ── Main Translation Screen Handlers ──────────────────────────────────
        private async void TranslateButton_Click(object sender, RoutedEventArgs e)
        {
            string source = SourceTextBox.Text;
            if (string.IsNullOrWhiteSpace(source)) return;

            LoadingRing.Visibility = Visibility.Visible;
            LoadingRing.IsActive = true;
            TranslateButton.IsEnabled = false;

            try
            {
                string sourceLang = (SourceLangCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "auto";
                string targetLang = (TargetLangCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? SettingsManager.Current.DefaultTargetLang ?? "zh-CN";

                SettingsManager.RecordLanguageUsed(targetLang);

                string result = await _translator.TranslateAsync(source, targetLang, sourceLang);
                TargetTextBox.Text = result;
            }
            catch (Exception ex)
            {
                TargetTextBox.Text = $"Error: {ex.Message}";
            }
            finally
            {
                LoadingRing.IsActive = false;
                LoadingRing.Visibility = Visibility.Collapsed;
                TranslateButton.IsEnabled = true;
            }
        }

        private void SourceTextBox_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
            {
                var ctrlState = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control);
                bool isCtrlDown = (ctrlState & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down;

                var shiftState = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift);
                bool isShiftDown = (shiftState & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down;

                // Ctrl+Enter always translates; Enter without Shift in single-line text also translates
                if (isCtrlDown || (!isShiftDown && !SourceTextBox.Text.Contains('\n') && !string.IsNullOrWhiteSpace(SourceTextBox.Text)))
                {
                    TranslateButton_Click(this, null);
                    e.Handled = true;
                }
            }
        }

        private void SourceTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            int count = SourceTextBox.Text?.Length ?? 0;
            CharCountText.Text = $"{count} character{(count == 1 ? "" : "s")}";
        }

        private void SwapLangButton_Click(object sender, RoutedEventArgs e)
        {
            int sourceIdx = SourceLangCombo.SelectedIndex;
            int targetIdx = TargetLangCombo.SelectedIndex;

            if (sourceIdx > 0)
            {
                SourceLangCombo.SelectedIndex = targetIdx + 1;
                TargetLangCombo.SelectedIndex = Math.Max(0, sourceIdx - 1);
            }
        }

        private async void PasteButton_Click(object sender, RoutedEventArgs e)
        {
            var dataPackageView = Clipboard.GetContent();
            if (dataPackageView.Contains(StandardDataFormats.Text))
            {
                SourceTextBox.Text = await dataPackageView.GetTextAsync();
            }
        }

        private void ClearSourceButton_Click(object sender, RoutedEventArgs e)
        {
            SourceTextBox.Text = string.Empty;
            TargetTextBox.Text = string.Empty;
        }

        private void CopyTargetButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(TargetTextBox.Text))
            {
                var package = new DataPackage();
                package.SetText(TargetTextBox.Text);
                Clipboard.SetContent(package);
            }
        }

        private void TestPopup_Click(object sender, RoutedEventArgs e)
        {
            _popup ??= new QuickPopup();
            _popup.ShowAndTranslate("Hello! This is a test of DoubleTake quick translation popup.");
        }
    }
}
