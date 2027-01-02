> [Documentation Hub](../README.md) / Flows / Popup to Regional Top-Up Journey

# Quick Popup to Regional Top-Up & Recovery Flow

End-to-end client journey from a non-technical user's first `select -> double Ctrl` lookup through low-balance warning, regional top-up, and cross-PC Recovery Key restoration.

## 1. End-to-End Sequence

```text
[1. Zero-Config First Lookup]
  User highlights text -> Double-tap Ctrl -> GlobalHotkey -> QuickPopup
    -> TranslationService -> POST /v1/translate (X-Device-Id + OS HomeGeographicRegion)
    -> 5,000-char Welcome Trial auto-provisions -> Popup renders translation (no meter clutter)
    -> User presses R -> POST /v1/refine (with in-memory refineToken) -> Free 0x AI Refine

[2. Low / Empty Balance Handoff]
  Balance < 5,000 (or 402 INSUFFICIENT_BALANCE)
    -> QuickPopup shows compact LowBalanceBar ("Top Up")
    -> Click fires OnOpenTopUpRequested -> App.xaml.cs -> MainWindow.OpenSettingsAndTopUp()
    -> Opens TopUpDialog scoped strictly to active region ('cn' or 'global')

[3. Regional Checkout & Key Persistence]
  cn:     Select pack -> WeChat Pay / Alipay -> local QRCoder PNG in #FFFFFF card
          -> 2s poll -> status='paid' -> save Recovery Key in PasswordVault -> 1-click Copy prompt
  global: Select pack -> StoreContext.RequestPurchaseAsync -> GetCustomerCollectionsIdAsync
          -> POST /v1/billing/msstore/redeem -> server verifies & consumes -> balance updated
          -> On reinstall / crash: startup TryStartupMsStoreRestoreAsync -> /msstore/restore
```

## 2. Module Handoffs

1. **Core Translation ([core-translation-and-byok.md](../modules/core-translation-and-byok.md)):** Captures text, runs Official Cloud or BYOK translation, keeps `_activeRefineToken` strictly in RAM, and emits `OnOpenTopUpRequested` on low/empty balance.
2. **Cloud Wallet & Checkout ([cloud-wallet-and-checkout.md](../modules/cloud-wallet-and-checkout.md)):** Syncs `WalletSnapshotDto`, enforces OS region detection and post-purchase region lock, executes CN QR or Global MS Store checkout, and persists `DoubleTake_RecoveryKey` in `PasswordVault`.

## 3. Related References

- Module Atlas: [module-atlas.md](../architecture/module-atlas.md)
- RFC & Design: [RFC-001](../architecture/rfc-001-cloud-wallet-billing-and-msix.md) · [Stage 3 UX Spec](../design/cloud-wallet-and-checkout-ux.md)
- Decisions: [ADR-001](../decisions/ADR-001-dual-msix-and-unpackaged-packaging.md) · [ADR-002](../decisions/ADR-002-os-region-detection-and-prepurchase-lock.md)
