> [Documentation Hub](../README.md) / Architecture / RFC-001

# RFC-001: Client Cloud Wallet, Dual Checkout & MSIX Packaging Architecture

**Status:** Implemented (Windows CI/Store QA Pending) · **Implements:** `REQ-CLD-01..07`, `REQ-PKG-01..03`, `NFR-UX-02`, `NFR-SEC-02`, `NFR-REL-02`

## 1. Context & Constraints

The `v1.0.2+` WinUI 3 client currently couples Official Cloud access to a legacy 1-Year Pass License Key input (`CloudLicenseKey`) and builds primarily as an unpackaged Inno Setup `.exe`. Wave 1 replaces 1-Year Pass UI with region-aware **Prepaid Character Packs** (`cn` WeChat/Alipay QR + `global` Microsoft Store Native IAP) while shipping dual Windows builds (**MSIX `runFullTrust`** + **unpackaged `.exe`**).

Invariants that cannot break:
- **Zero-Trust Client Billing (`NFR-SEC-02`):** Client never credits balances locally; every balance update comes strictly from `doubletake-engine`.
- **Encrypted Local Secrets (`NFR-SEC-01`):** Recovery Keys and all 6 BYOK engine keys remain strictly in Windows `PasswordVault` (never `settings.json` or logs).
- **Native Hotkey & History Parity (`REQ-PKG-01`, `NFR-REL-01`):** MSIX packaging must preserve `WH_KEYBOARD_LL`, `SendInput`, fullscreen detection, and `%USERPROFILE%\.doubletake\history.json`.

## 2. Proposed Design

### 2.1 Service & Module Boundaries (`src/DoubleTake/Services/`)

```text
QuickPopup / MainWindow / TopUpDialog (Views)
   │
   ├── TranslationService     (BYOK direct dispatch + Official Cloud /v1/translate & /v1/refine)
   │      └── In-memory ActiveRefineToken (never persisted to disk; cleared on new source text)
   │
   ├── CloudWalletService     (GET /v1/wallet, POST /v1/wallet/region, POST /v1/wallet/attach)
   │      ├── RegionDetector  (Windows HomeGeographicRegion == "CN" -> "cn", else "global")
   │      └── PasswordVault   (persists CloudRecoveryKey alongside existing BYOK secrets)
   │
   └── CloudBillingService    (GET /v1/billing/catalog + pluggable ICheckoutAdapter)
          ├── CnQrCheckoutAdapter  (POST /v1/billing/cn/orders, QR bitmap render, 2s poll loop)
          └── MsStoreIapAdapter    (StoreContext + InitializeWithWindow + /msstore/redeem & /restore)
```

### 2.2 Packaging Runtime Detection & Dual Build (`DoubleTake.csproj`)
Introduce a single MSBuild build switch (`-p:BuildVariant=StoreMsix` vs default `UnpackagedExe`):
- **`StoreMsix`:** Sets `<WindowsPackageType>MSIX</WindowsPackageType>`, binds Partner Center `Identity Name` & `Publisher` in `Package.appxmanifest`, retains `<rescap:Capability Name="runFullTrust" />` and `DoubleTakeStartup` `StartupTask`.
- **`UnpackagedExe`:** Sets `<WindowsPackageType>None</WindowsPackageType>` and feeds existing `installer.iss` (Inno Setup) with zero regressions.
- **Runtime Guard (`PackageIdentityHelper.IsPackaged()`):** Safely probes `Windows.ApplicationModel.Package.Current` once at startup. `MsStoreIapAdapter` executes `StoreContext` calls only when `IsPackaged() == true`; in unpackaged `.exe` `global` builds, Top Up surfaces a clean prompt directing the user to install from the Microsoft Store or attach an existing Recovery Key.

### 2.3 Checkout & Crash-Safe Recovery Flows
1. **China (`cn` — Works on BOTH MSIX and `.exe`):**
   - `CnQrCheckoutAdapter` calls `POST /v1/billing/cn/orders`, renders the returned `qrCodeUrl` inside a native Fluent 2 `ContentDialog` using a lightweight local QR renderer (zero external QR image URLs), and polls `GET /v1/billing/cn/orders/:id` every `2 s` using a cancellable `CancellationTokenSource` (aborted cleanly on dialog close or order expiry).
   - On `status == "paid"`, persists `recoveryKey` (if newly issued) to `PasswordVault`, refreshes `CloudWalletService`, and shows the 1-click **"Copy Recovery Key"** confirmation state.
2. **Global (`global` — MSIX Microsoft Store Native IAP):**
   - `MsStoreIapAdapter` initializes `StoreContext.GetDefault()` with the main window HWND via `WinRT.Interop.InitializeWithWindow.Initialize(context, hwnd)`.
   - Calls `RequestPurchaseAsync(storeProductId)` -> on success acquires a short-lived signed token via `GetCustomerCollectionsIdAsync(serviceTicket, walletHint)` -> posts `{ collectionsId, productId, walletKey?, deviceId }` to `POST /v1/billing/msstore/redeem`.
   - **Startup Auto-Recovery (`NFR-REL-02`):** On every MSIX launch (non-blocking background task) and via Settings **"Sync / Restore Purchases"**, calls `POST /v1/billing/msstore/restore` with a fresh Store Collections ID so any crashed mid-flight consumable purchase is redeemed and any reinstall on a new PC restores the linked `global` wallet automatically.

### 2.4 Translation & Token-Bound Refine Lifecycle (`REQ-CLD-04`)
- `TranslationService` parses `WalletSnapshot` (`balanceChars`, `tier`, `region`, `regionLocked`, `billedChars`, `refineToken`) from `/v1/translate` responses and notifies `CloudWalletService` to update the Settings balance bar and low-balance state (`<5,000` chars).
- `QuickPopup` and `MainWindow` hold `ActiveRefineToken` + `RemainingRefines` (`2`) strictly in memory for the current source text. Pressing `R` (`✨ Refine`) sends `refineToken` to `/v1/refine` (`0x` cost); once `0` refines remain or `INVALID_REFINE_TOKEN` is returned, the Refine button displays a calm tooltip rather than failing silently.
- On `402 INSUFFICIENT_BALANCE`, the popup displays a compact inline action ("Balance empty — Top Up in Settings or switch to BYOK").

### 2.5 Settings & Credential Migration (`REQ-CLD-07`, `NFR-REL-01`)
- Rename `CloudLicenseKey` in `PasswordVault` to `CloudRecoveryKey` on startup (automatically migrating any existing stored key without touching BYOK secrets, `history.json`, or `ExcludedProcesses`).
- Remove `CloudRegion == "auto"` ambiguity by initializing `CloudRegion` from `GlobalizationPreferences.HomeGeographicRegion` (`CN` -> `cn`, else `global`) on fresh install and syncing `CloudRegionLocked` from `GET /v1/wallet`.

## 3. Alternatives Considered

| Option | Pros | Cons / Why Rejected |
| :--- | :--- | :--- |
| **Dual MSIX + `.exe` from one `.csproj` (Chosen)** | Enables native MS Store IAP globally while preserving GitHub `.exe` & CN direct installs | Requires runtime `IsPackaged()` guard and Store manifest identity config |
| External Web Browser Checkout for All Regions | Avoids MSIX `StoreContext` integration | High checkout drop-off for non-technical global users; forces manual VAT/MoR handling |
| Separate CN and Global Binaries | Simpler conditional UI | Doubles release matrix and breaks users traveling or switching region before first purchase |

## 4. Phased Delivery Plan (After Stage 3 Design Sign-Off)

1. PR 1: `CloudWalletService`, OS region detector, `PasswordVault` `CloudRecoveryKey` migration, `TranslationService` `WalletSnapshot` + `ActiveRefineToken` integration, removal of legacy 1-Year Pass UI.
2. PR 2: `CloudBillingService`, `CnQrCheckoutAdapter` + Fluent 2 QR `ContentDialog`, `MsStoreIapAdapter` + startup restore/recovery.
3. PR 3: Dual `StoreMsix` / `UnpackagedExe` MSBuild targets, Windows CI packaging workflow, Stage 4/5 vault sync, plus synchronized `README.md`, `PRIVACY.md`, and `TERMS.md`.
