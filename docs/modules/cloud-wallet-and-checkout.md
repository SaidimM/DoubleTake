> [Documentation Hub](../README.md) / Modules / Cloud Wallet & Regional Checkout

# Cloud Wallet & Regional Checkout Module

Manages OS-detected regional defaults (`cn` vs `global`), Settings balance & mode display, Recovery Key backup/attach in Windows `PasswordVault`, CN in-app WeChat Pay / Alipay QR checkout, and Global Microsoft Store Developer-Managed Consumables with startup auto-recovery.

| Layer | Paths / Symbols |
| :--- | :--- |
| **UI Surfaces** | [MainWindow.xaml](../../src/DoubleTake/Views/MainWindow.xaml) (`DoubleTakeConfigPanel`), [TopUpDialog.xaml](../../src/DoubleTake/Views/TopUpDialog.xaml) |
| **Wallet & Checkout Services** | [CloudWalletService.cs](../../src/DoubleTake/Services/CloudWalletService.cs), [MsStoreIapService.cs](../../src/DoubleTake/Services/MsStoreIapService.cs), [PackageIdentityHelper.cs](../../src/DoubleTake/Services/PackageIdentityHelper.cs) |
| **Local Storage** | `%USERPROFILE%\.doubletake\settings.json` · `PasswordVault` (`DoubleTake_RecoveryKey`) |

## 1. State Machine & Transitions

| Transition | Trigger | Preconditions | Side Effects |
| :--- | :--- | :--- | :--- |
| Initial Region Detection | Fresh startup (`SettingsManager.LoadSettings`) | No saved `cn`/`global` region | Reads `GlobalizationPreferences.HomeGeographicRegion` (`CN` -> `cn`, else `global`) |
| Pre-Purchase Region Switch | `CloudRegionCombo_SelectionChanged` | `CloudRegionLocked == false` | Calls `POST /v1/wallet/region`, updates local region & checkout mode |
| CN QR Checkout | `TopUpDialog` -> **Generate QR Code** (`cn`) | Valid `cn` pack & channel (`wechat_qr`/`alipay_qr`) | Calls `POST /v1/billing/cn/orders`, renders local `200×200 px` PNG QR via `QRCoder`, polls every `2 s` until `paid` or `expired` |
| Global MS Store IAP | `TopUpDialog` -> **Buy with Microsoft Store** (`global`) | `PackageIdentityHelper.IsPackaged() == true` | Invokes `StoreContext.RequestPurchaseAsync` -> `GetCustomerCollectionsIdAsync` -> `POST /v1/billing/msstore/redeem` |
| Startup Crash-Recovery & Restore | `MainWindow` launch / **Sync / Restore** button | Packaged MSIX + `global` region | Calls `POST /v1/billing/msstore/restore` to redeem crashed purchases and restore linked balance |
| Recovery Key Attach | Settings -> **Attach Key** | Valid `DT-XXXX-XXXX-XXXX` | Calls `POST /v1/wallet/attach`, persists key in `PasswordVault`, syncs balance & locked region |

## 2. UI Surfaces & Interactions

- **Settings Cloud Card:** Balance summary, **Top Up Characters**, conditional **Sync / Restore**, transparent mode rates (`Fast MT 1x`, `Hybrid 1x`, `Smart LLM 0.2x`), Region dropdown (disabled with lock caption once paid), and Recovery Key Copy/Attach strip.
- **`TopUpDialog`:** `440 px` modal stacking 3 pack cards (`100k`/`300k`/`1M`), high-contrast `#FFFFFF` QR container in CN, native Store IAP in packaged Global, and graceful fallback notice in unpackaged `.exe` Global.

## 3. Hard Invariants & Rejection Matrix

| Rule / Scenario | Client Behavior | Enforcement Detail |
| :--- | :--- | :--- |
| Zero-trust client billing (`NFR-SEC-02`) | Balance updated strictly from server responses | Never increments `BalanceChars` locally |
| Unpackaged `.exe` in `global` | Shows Store-required notice; never calls `StoreContext` | Guarded by `PackageIdentityHelper.IsPackaged()` |
| Dialog closed mid-QR polling | Polling loop cancelled immediately | `TopUpDialog_Closing` cancels `_pollCts` |
| Region locked (`regionLocked == true`) | Disables region dropdown with clear lock caption | Synced from server `WalletSnapshotDto` |
| Legacy `DoubleTake_LicenseKey` in Vault | Auto-migrated to `DoubleTake_RecoveryKey` | Handled transparently in `SettingsManager.LoadSettings` |

## 4. Engine API Endpoints Consumed

| Method & Route | Caller | Purpose |
| :--- | :--- | :--- |
| `GET /v1/wallet`, `POST /v1/wallet/{region,attach}` | `CloudWalletService` | Balance inspection, unpaid region switch, Recovery Key attach |
| `GET /v1/billing/catalog` | `TopUpDialog` | Fetch regional pack catalog |
| `POST /v1/billing/cn/orders`, `GET /v1/billing/cn/orders/:id` | `TopUpDialog` | CN WeChat/Alipay QR creation & 2s status polling |
| `POST /v1/billing/msstore/{redeem,restore}` | `MsStoreIapService` | Server-verified Global MS Store consumption & cross-PC restore |

## 5. Jump-to-Code Map

- **Services:** [CloudWalletService.cs](../../src/DoubleTake/Services/CloudWalletService.cs) · [MsStoreIapService.cs](../../src/DoubleTake/Services/MsStoreIapService.cs) · [PackageIdentityHelper.cs](../../src/DoubleTake/Services/PackageIdentityHelper.cs)
- **Views:** [TopUpDialog.xaml.cs](../../src/DoubleTake/Views/TopUpDialog.xaml.cs) · [MainWindow.xaml.cs](../../src/DoubleTake/Views/MainWindow.xaml.cs)
