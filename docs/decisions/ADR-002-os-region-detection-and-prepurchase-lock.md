> [Documentation Hub](../README.md) / Decisions / ADR-002

# ADR-002: Detect Default Region from Windows OS Region and Lock After First Purchase

**Status:** Accepted · **Date:** 2027-01-02 · **RFC:** [RFC-001](../architecture/rfc-001-cloud-wallet-billing-and-msix.md)

## Context

DoubleTake maintains two commercial provider & billing stacks: `cn` (Youdao/Qwen + WeChat/Alipay QR in CNY) and `global` (Google Cloud/Gemini + Microsoft Store IAP in USD/local Store currency). Detecting region solely from IP (`CF-IPCountry`) misclassifies Mainland China users who happen to run a VPN on installation day, while allowing unrestricted post-purchase region switching enables cross-region price arbitrage against Google Cloud MT costs.

## Decision

Initialize default Official Cloud region from `Windows.System.UserProfile.GlobalizationPreferences.HomeGeographicRegion` (`CN` -> `cn`, all others -> `global`). Allow users to switch region freely in Settings **only while paid balance is `0`** (prior to first paid purchase), and lock the wallet's region permanently once the first paid pack commits (`REQ-CLD-02`, `REQ-WAL-02`).

## Consequences

- **Positive:** Eliminates VPN misdetection during onboarding for Mainland China users while guaranteeing zero cross-region margin arbitrage after purchase.
- **Negative:** Users who permanently relocate between CN and Global after buying a pack must finish their existing regional balance or start a new Recovery Key for the other region.
