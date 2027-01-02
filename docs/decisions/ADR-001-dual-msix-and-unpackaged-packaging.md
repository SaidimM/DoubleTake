> [Documentation Hub](../README.md) / Decisions / ADR-001

# ADR-001: Dual MSIX (`runFullTrust`) and Unpackaged `.exe` Packaging

**Status:** Accepted · **Date:** 2027-01-02 · **RFC:** [RFC-001](../architecture/rfc-001-cloud-wallet-billing-and-msix.md)

## Context

DoubleTake currently distributes as an unpackaged Inno Setup `.exe` (`installer.iss`) on GitHub Releases. Supporting **Microsoft Store Native IAP** (`Windows.Services.Store.StoreContext`) for non-technical global users requires an MSIX-packaged Microsoft Store build, while GitHub and Mainland China direct-download users still benefit from a standalone `.exe` installer that supports all 6 BYOK engines and built-in WeChat Pay / Alipay QR checkout.

## Decision

Build both **MSIX (`runFullTrust`)** and **unpackaged `.exe`** artifacts from the single WinUI 3 project (`DoubleTake.csproj`) using an MSBuild `BuildVariant` property (`StoreMsix` vs `UnpackagedExe`) and a lightweight runtime `IsPackaged()` guard around `StoreContext` calls.

## Consequences

- **Positive:** Unlocks Microsoft Store distribution, automatic Store updates, and 1-click Global consumable IAP while preserving `WH_KEYBOARD_LL` global hotkeys (`runFullTrust`) and zero-regression `.exe` parity for GitHub and CN users.
- **Negative:** Requires maintaining Partner Center Store identity metadata, a brief `runFullTrust` reviewer justification during Store certification, and validating both package variants in release QA (`AC-12`).
