> [Documentation Hub](../README.md) / [Requirements](./README.md) / Cloud Wallet & Packaging

# 02. Official Cloud Wallet, Checkout & Packaging Requirements

**ID Prefix:** `REQ-CLD-*`, `REQ-PKG-*` · **As-Built Cards:** [cloud-wallet-and-checkout.md](../modules/cloud-wallet-and-checkout.md)

## 1. Capability Overview & Boundaries

This domain specifies how the DoubleTake desktop client integrates with `doubletake-engine` for zero-config Official Cloud translation, region-aware Prepaid Character Packs, in-app CN/Global top-ups, Recovery Key portability, and dual Windows packaging (MSIX for Microsoft Store + unpackaged `.exe`).

## 2. Official Cloud Wallet & Checkout (`REQ-CLD-*`)

### `REQ-CLD-01` `[Target]` — Zero-Config Welcome Trial & Anxiety-Free Balance UX
- **Actor:** Non-technical user launching DoubleTake for the first time.
- **Behavior:** Activate Official DoubleTake Cloud immediately with zero login or API key prompts using the device's `5,000`-character Welcome Trial. Display detailed remaining characters and pack status inside Settings—never cluttering the quick cursor popup with a ticking character counter. Show a single unobtrusive low-balance banner when remaining characters fall below `5,000`, and show a clear top-up / BYOK prompt when balance reaches `0`.
- **Invariants & Rejections:** Never block first-run `select -> double Ctrl` behind an account wall or paywall while trial characters remain.
- **Verified By:** `AC-06`.

### `REQ-CLD-02` `[Target]` — Region Auto-Detection & Pre-Purchase Region Lock
- **Actor:** Desktop client initializing Official Cloud for a new installation.
- **Behavior:** Detect the default billing/routing region from the Windows OS / Store geographic region (`CN` -> `cn`, all others -> `global`) rather than raw IP alone (preventing VPN misdetection). Allow the user to review or switch between `cn` (Youdao + Qwen, CNY WeChat/Alipay) and `global` (Google + Gemini, MS Store IAP) **only while paid balance is `0`**. Once a paid pack is purchased, display the locked region clearly and disable region switching on that wallet.
- **Invariants & Rejections:** Prevent UI actions that attempt to spend a `cn`-locked wallet on `global` providers or vice versa.
- **Verified By:** `AC-07`.

### `REQ-CLD-03` `[Target]` — Transparent Engine Mode & Metering Selector
- **Actor:** Official Cloud user configuring translation speed vs. AI preference in Settings.
- **Behavior:** Let users choose among `Fast MT` (`1x` chars, `✨ AI Refine` included free), `Hybrid` (`1x` chars, instant MT + automatic free Refine on multi-word inputs), and `Smart LLM` (`0.2x` chars — up to `5x` stretch from the same pack, min `20` chars/call), presenting clear plain-language descriptions of speed and character mileage.
- **Invariants & Rejections:** Never advertise standalone `Smart LLM` as unlimited or free.
- **Verified By:** `AC-08`.

### `REQ-CLD-04` `[Target]` — Token-Bound `✨ Refine` Pass-Through
- **Actor:** User pressing `R` or clicking `✨ Refine` inside the quick popup or Workspace after a `fast` Official Cloud translation.
- **Behavior:** Store the short-lived refine token returned by `doubletake-engine` in memory alongside the active popup/workspace translation and send it automatically on refinement requests (`0x` extra chars, up to `2` refines per translation). Disable or inform the user cleanly when the 2-refine allowance is reached or the token expires.
- **Invariants & Rejections:** Never persist refine tokens to disk or reuse a token across unrelated source texts.
- **Verified By:** `AC-08`.

### `REQ-CLD-05` `[Target]` — China Built-In WeChat Pay & Alipay QR Top-Up Dialog
- **Actor:** User in the `cn` region clicking "Top Up" (on either Microsoft Store MSIX or direct `.exe`).
- **Behavior:** Fetch the `cn` pack catalog from `doubletake-engine`, display a native Fluent 2 checkout dialog with pack tiers and payment method toggle (`WeChat Pay` / `Alipay`), request a pending QR order, render the scannable QR code cleanly inside the app, poll order status until settled or expired, refresh the displayed balance automatically upon payment, and show a 1-click **"Copy Recovery Key"** prompt on first paid top-up.
- **Invariants & Rejections:** Never require Microsoft Store login or external browser checkout for `cn` purchases; cancel polling cleanly if the dialog closes or the QR expires.
- **Verified By:** `AC-09`.

### `REQ-CLD-06` `[Target]` — Global Microsoft Store Consumable IAP & Crash-Safe Recovery
- **Actor:** User in the `global` region running the Microsoft Store MSIX build.
- **Behavior:** Fetch the `global` pack catalog, invoke native Windows Store purchase UI for the selected Developer-Managed Consumable add-on, acquire a short-lived signed Store Collections ID, submit it to `doubletake-engine` for server-side verification and `/collections/consume` fulfillment, and update the local balance only upon server confirmation. On every startup (and via a "Restore / Sync Purchases" action), automatically detect any unfulfilled Store consumables or linked Microsoft Store wallet identity and complete redemption or restore the existing balance.
- **Invariants & Rejections:** Never grant local characters directly from client-side purchase callbacks without server confirmation. If running an unpackaged `.exe` in `global` mode where Store IAP is unavailable, show a clear message directing the user to the Microsoft Store build or Recovery Key restore (or Wave 2 web fallback).
- **Verified By:** `AC-10`.

### `REQ-CLD-07` `[Target]` — Recovery Key Portability & Retirement of 1-Year Pass UI
- **Actor:** Paying user migrating to a new PC or upgrading from `v1.0.x`.
- **Behavior:** Remove all legacy 1-Year Pass activation controls, expiry dates, `10/day` free-tier labels, and 3-device notices from Settings and popup UI. Provide a clean **"Recovery Key (`DT-XXXX-XXXX-XXXX`)"** section in Settings to copy the current key (stored in `PasswordVault`) or paste an existing key to attach to an existing prepaid wallet.
- **Invariants & Rejections:** Automatically migrate legacy `settings.json` fields without crashing or losing user BYOK keys, history, or process exclusions.
- **Verified By:** `AC-11`.

## 3. Packaging, Distribution & Public Docs (`REQ-PKG-*`)

### `REQ-PKG-01` `[Target]` — Microsoft Store MSIX Package (`runFullTrust`)
- **Actor:** Maintainer publishing DoubleTake to the Microsoft Store.
- **Behavior:** Produce a Store-ready MSIX package (`x64`) with `runFullTrust` capability preserving full Win32 `WH_KEYBOARD_LL` hotkey capture, `SendInput` text replacement, `PasswordVault`, system tray, and `StoreContext` IAP integration.
- **Invariants & Rejections:** Store packaging must not break fullscreen game detection, startup registration, or local `%USERPROFILE%\.doubletake\` history persistence.
- **Verified By:** `AC-12`.

### `REQ-PKG-02` `[Target]` — Direct Unpackaged Installer (`.exe`) Parity
- **Actor:** GitHub or direct-download Windows user.
- **Behavior:** Continue building the unpackaged Inno Setup `.exe` installer from the same codebase with full parity for all 6 BYOK engines, Official Cloud Welcome Trial, Recovery Key restore, and built-in `cn` WeChat Pay / Alipay QR checkout.
- **Invariants & Rejections:** Unpackaged builds must degrade Store-only IAP calls gracefully without runtime crashes.
- **Verified By:** `AC-12`.

### `REQ-PKG-03` `[Live]` — Same-PR Public Documentation & Legal Sync
- **Actor:** Maintainer shipping the Wave 1 client release.
- **Behavior:** Update public [README.md](../../README.md), update [PRIVACY.md](../../PRIVACY.md) (distinguishing BYOK vs. Official Cloud wallet/ledger metadata and zero-retention pass-through), and add `TERMS.md` (metering rates, regional wallet lock, non-expiring credits, refund posture) in the same shipping PR that activates Wave 1 runtime behavior.
- **Invariants & Rejections:** Public documentation must never advertise unshipped capabilities or retain retired 1-Year Pass claims after Wave 1 merges.
- **Verified By:** `AC-13`.

### `REQ-PKG-04` `[Deferred]` — Native macOS Client (`Post-$99 Profit Gate`)
- **Actor:** macOS user after Windows clears `$99` net profit.
- **Behavior:** Deliver a native Swift/SwiftUI macOS companion distributed as a notarized `.dmg` connecting to the same `doubletake-engine` Prepaid Character Wallet backend.
- **Invariants & Rejections:** Deferred until the Windows profit gate is met.
- **Verified By:** Deferred to macOS wave.
