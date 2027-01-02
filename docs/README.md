# DoubleTake Desktop Client Documentation Hub

Welcome to the Git-native Spec & Knowledge Vault for **DoubleTake** (MIT-licensed WinUI 3 Windows desktop client, Wave 1 Prepaid Character Packs implemented on `feat/wave1-prepaid-packs`).
Every abstraction layer has a single source of truth; link by relative path or permanent ID (`REQ-*`, `NFR-*`, `AC-*`, `ADR-XXX`) rather than duplicating facts.

## Question Router

| What are you trying to understand? | Start Here |
| :--- | :--- |
| Product vision, personas, wave map, packaging, and non-goals | [Stage 0: Product Charter](./product/charter.md) |
| Living client requirements, NFRs, acceptance criteria, and glossary | [Stage 1: Living Requirements](./requirements/README.md) |
| As-built source-to-surface ownership map | [Module Atlas](./architecture/module-atlas.md) |
| Wave 1 client architecture RFC (wallet, checkout, MSIX dual-build) & ADRs | [RFC-001](./architecture/rfc-001-cloud-wallet-billing-and-msix.md) · [ADRs](./decisions/ADR-001-dual-msix-and-unpackaged-packaging.md) |
| Wave 1 Fluent 2 UX spec (wallet card, CN QR & Global IAP dialogs, edge states) | [Stage 3: Cloud Wallet & Checkout UX](./design/cloud-wallet-and-checkout-ux.md) |
| End-to-end Quick Popup to regional Top-Up & Recovery flow | [Popup to Top-Up Flow](./flows/popup-to-topup-journey.md) |
| QA traceability matrix & Windows/Store verification gates | [Stage 5: Traceability Matrix](./testing/traceability-matrix.md) |
| Dual MSIX/`.exe` build & Microsoft Store Partner Center runbook | [Stage 6: Packaging & Store Runbook](./operations/packaging-and-store-release.md) |
| Cross-repo product, monetization, and compliance decisions | [DECISIONS.md](./DECISIONS.md) |
| Fast AI context index (1-line summary per vault file) | [AI Router (`llms.txt`)](./llms.txt) |
| Installation, keyboard shortcuts, privacy, and cloud terms | [README.md](../README.md) · [PRIVACY.md](../PRIVACY.md) · [TERMS.md](../TERMS.md) |

## Vault Topology & Stage Status

| Stage | Directory | Status | Entry Point |
| :--- | :--- | :--- | :--- |
| **Stage 0 — Strategy & Charter** | `docs/product/` | Approved Baseline | [charter.md](./product/charter.md) |
| **Stage 1 — Living Requirements** | `docs/requirements/` | Approved (Windows QA Pending for `[Target]` ACs) | [requirements/README.md](./requirements/README.md) |
| **Stage 2 — Architecture & ADRs** | `docs/architecture/`, `docs/decisions/` | Implemented | [module-atlas.md](./architecture/module-atlas.md), [RFC-001](./architecture/rfc-001-cloud-wallet-billing-and-msix.md), [ADR-001](./decisions/ADR-001-dual-msix-and-unpackaged-packaging.md), [ADR-002](./decisions/ADR-002-os-region-detection-and-prepurchase-lock.md) |
| **Stage 3 — Experience & Design** | `docs/design/` | Approved & Implemented | [cloud-wallet-and-checkout-ux.md](./design/cloud-wallet-and-checkout-ux.md) |
| **Stage 4 — As-Built Code Truth** | `docs/modules/`, `docs/flows/` | Synced to Wave 1 Code | [core-translation-and-byok.md](./modules/core-translation-and-byok.md), [cloud-wallet-and-checkout.md](./modules/cloud-wallet-and-checkout.md), [popup-to-topup-journey.md](./flows/popup-to-topup-journey.md) |
| **Stage 5 — Verification & QA** | `docs/testing/` | Windows Build & Store Sandbox Pending | [traceability-matrix.md](./testing/traceability-matrix.md) |
| **Stage 6 — Operations & Releases** | `docs/operations/` | Live Runbook | [packaging-and-store-release.md](./operations/packaging-and-store-release.md) |

## Historical & Collateral Docs

- [MVP_SCOPE.md](./MVP_SCOPE.md) — Early v1.0 QuickTranslator MVP design reference (superseded by Stage 0–3 vault docs).
- [PROMO_VIDEO_CONCEPT.md](./PROMO_VIDEO_CONCEPT.md) — Promotional video production notes.

## Maintenance Rules

- Write 100% of vault documents, ADRs, RFCs, and runbooks in English.
- Keep all active vault documents free of raw Mermaid code fences; use `8px`-grid native SVGs under `docs/assets/diagrams/`.
- Update Stage 1 status tags, Stage 4 module cards, Stage 5 traceability, `README.md`, `PRIVACY.md`, and `TERMS.md` in the same PR as any runtime change.
