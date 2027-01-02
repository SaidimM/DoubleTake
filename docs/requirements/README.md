> [Documentation Hub](../README.md) / Requirements / Living Product Specification

# DoubleTake Desktop Client — Living Product Requirements (Stage 1 SSOT)

**Status:** Approved Baseline · **Last Updated:** 2027-01-02 · **Charter:** [Product Charter](../product/charter.md)

## 1. Status Tag Legend

- **`[Live]`** — Implemented in the `v1.0.2+` Windows WinUI 3 client baseline (`main`).
- **`[Target]`** — Approved for Wave 1 (Prepaid Character Packs UI, region-aware CN/Global top-up checkout, MSIX Microsoft Store packaging, and legacy 1-Year Pass UI removal).
- **`[Deferred]`** — Documented for boundary clarity; out of scope for Wave 1.

## 2. Domain Specification Index

| Spec File | Scope | ID Prefix | Status Mix |
| :--- | :--- | :--- | :--- |
| [01-core-translation-and-ux.md](./01-core-translation-and-ux.md) | Hotkey capture, cursor popup, AI Refine toggle, Workspace, History, Exclusions, and 6 direct BYOK engines | `REQ-UX-*`, `REQ-BYOK-*` | Live / Deferred |
| [02-cloud-wallet-and-packaging.md](./02-cloud-wallet-and-packaging.md) | Official Cloud wallet UX, region lock, CN QR checkout, Global MS Store IAP, 1-Year Pass UI removal, MSIX/.exe dual packaging | `REQ-CLD-*`, `REQ-PKG-*` | Target / Deferred |
| [03-non-functional-and-ac.md](./03-non-functional-and-ac.md) | Fluent 2 UX, credential security, reliability, resource footprint NFRs & Master Acceptance Criteria Matrix | `NFR-*`, `AC-*` | Live / Target |
| [domain-glossary.md](./domain-glossary.md) | Canonical UI terms, shortcuts, supported engine identifiers, and copy/localization rules | — | Living |

## 3. Legacy Baseline Alignment Note

The live `v1.0.2+` client currently renders a legacy 1-Year Pass License Key input and `10/day` free-tier copy in Settings, as well as public `README.md` / `PRIVACY.md` wording matching that build. Wave 1 retires all 1-Year Pass UI (`REQ-CLD-07`) and updates `README.md`, `PRIVACY.md`, and `TERMS.md` in the **same shipping PR** (`REQ-PKG-03`).

## 4. Wave 1 Release Gate (`[Target]` Requirements)

Wave 1 is ready for release only when all of the following `[Target]` items transition to `[Live]` with verified end-to-end tests:

- **Cloud Wallet & Checkout:** `REQ-CLD-01` through `REQ-CLD-07` (Welcome Trial & balance display, region auto-detection & pre-purchase switching, transparent metering mode selector, token-bound Refine pass-through, CN WeChat/Alipay QR dialog, Global Microsoft Store IAP + startup recovery, Recovery Key copy/restore, and legacy 1-Year Pass UI removal).
- **Packaging & Docs Sync:** `REQ-PKG-01` through `REQ-PKG-03` (MSIX `runFullTrust` Store package, unpackaged `.exe` parity, and synchronized `README.md` / `PRIVACY.md` / `TERMS.md`).
- **NFRs & Acceptance Criteria:** `NFR-UX-02`, `NFR-REL-02`, and `AC-01` through `AC-13`.
