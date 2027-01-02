> [Documentation Hub](../README.md) / Architecture / Module Atlas

# DoubleTake Desktop Client — As-Built Module Atlas

Ownership map of the Windows WinUI 3 codebase (`src/DoubleTake/` -> local persistence / `PasswordVault` -> `doubletake-engine` / BYOK APIs -> Module Cards).

| Domain Module | Source Files | Local State / Secrets | External Boundary | Module Card |
| :--- | :--- | :--- | :--- | :--- |
| **Core Translation, Popup & BYOK** | [QuickPopup.xaml.cs](../../src/DoubleTake/Views/QuickPopup.xaml.cs), [TranslationService.cs](../../src/DoubleTake/Services/TranslationService.cs), [GlobalHotkey.cs](../../src/DoubleTake/Services/GlobalHotkey.cs), [ExclusionService.cs](../../src/DoubleTake/Services/ExclusionService.cs), [HistoryService.cs](../../src/DoubleTake/Services/HistoryService.cs) | `%USERPROFILE%\.doubletake\history.json`, `PasswordVault` (6 BYOK keys) | Direct BYOK APIs + `POST /v1/translate`, `POST /v1/refine` | [core-translation-and-byok.md](../modules/core-translation-and-byok.md) |
| **Cloud Wallet & Regional Checkout** | [CloudWalletService.cs](../../src/DoubleTake/Services/CloudWalletService.cs), [MsStoreIapService.cs](../../src/DoubleTake/Services/MsStoreIapService.cs), [PackageIdentityHelper.cs](../../src/DoubleTake/Services/PackageIdentityHelper.cs), [TopUpDialog.xaml.cs](../../src/DoubleTake/Views/TopUpDialog.xaml.cs), [MainWindow.xaml.cs](../../src/DoubleTake/Views/MainWindow.xaml.cs) | `%USERPROFILE%\.doubletake\settings.json`, `PasswordVault` (`DoubleTake_RecoveryKey`) | `/v1/wallet/*`, `/v1/billing/*`, Windows `StoreContext` | [cloud-wallet-and-checkout.md](../modules/cloud-wallet-and-checkout.md) |
| **App Lifecycle & Dual Packaging** | [App.xaml.cs](../../src/DoubleTake/App.xaml.cs), [TrayService.cs](../../src/DoubleTake/Services/TrayService.cs), [StartupService.cs](../../src/DoubleTake/Services/StartupService.cs), [DoubleTake.csproj](../../src/DoubleTake/DoubleTake.csproj), [Package.appxmanifest](../../src/DoubleTake/Package.appxmanifest), [installer.iss](../../installer.iss) | Named Mutex, Windows `StartupTask` / Registry | MSIX (`runFullTrust`) + Inno Setup `.exe` | Covered across module cards & Stage 6 runbook |
