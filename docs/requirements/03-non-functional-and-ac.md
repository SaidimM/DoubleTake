> [Documentation Hub](../README.md) / [Requirements](./README.md) / NFRs & Acceptance Criteria

# 03. Non-Functional Requirements & Acceptance Criteria

**ID Prefix:** `NFR-*`, `AC-*` · **Traceability:** [traceability-matrix.md](../testing/traceability-matrix.md)

## 1. Non-Functional Requirements

### User Experience & Accessibility (`NFR-UX-*`)
- **`NFR-UX-01` `[Live]` — Native Fluent 2 Integration:** Follow Windows 11 Fluent 2 materials (`Mica` / `Acrylic`), system light/dark theme sync, clean keyboard navigation (`Esc`, `R`, `Ctrl+C`, `Enter`), and non-intrusive cursor-anchored popup sizing with zero scrollbars on typical lookups.
- **`NFR-UX-02` `[Target]` — Non-Technical Clarity & Zero Meter Anxiety:** Keep the cursor popup free of per-call balance counters; present engine metering rates (`Fast MT 1x + Free Refine`, `Smart LLM 0.2x`), regional currency, and Recovery Key backup in clear, jargon-free copy for non-technical users.

### Security & Privacy (`NFR-SEC-*`)
- **`NFR-SEC-01` `[Live]` — Encrypted Local Secrets & Local-Only History:** All BYOK keys and Official Cloud Recovery Keys must reside solely in Windows `PasswordVault` (never plain-text files or logs). Translation history stays strictly local on disk.
- **`NFR-SEC-02` `[Target]` — Zero-Trust Client Billing:** Client must never mutate or credit Official Cloud character balances locally; every paid credit grant must originate from server-verified responses (`doubletake-engine`).

### Reliability & Compatibility (`NFR-REL-*`)
- **`NFR-REL-01` `[Live]` — Seamless Settings & History Preservation:** App updates and installer upgrades must preserve `%USERPROFILE%\.doubletake\history.json`, `PasswordVault` entries, process exclusions, and cleanly migrate deprecated engine keys.
- **`NFR-REL-02` `[Target]` — Crash-Safe Purchase Recovery:** Network interruptions or app crashes mid-checkout (both CN QR polling and Global MS Store consumable purchase) must recover cleanly on reopen or manual sync without losing paid funds or double-crediting.

### Performance & Resource Footprint (`NFR-PERF-*`)
- **`NFR-PERF-01` `[Live]` — Lightweight Native Footprint:** Maintain native desktop responsiveness (~150 MB active memory ceiling, near-zero idle CPU, instant popup render on double-tap `Ctrl` without Electron startup lag).

## 2. Master Acceptance Criteria Matrix

| AC ID | Status | Linked REQ / NFR | Verifiable Criterion (Given / When / Then) | Target Test Layer |
| :--- | :--- | :--- | :--- | :--- |
| `AC-01` | `[Live]` | `REQ-UX-01`, `REQ-UX-02`, `NFR-PERF-01` | Given highlighted text in an external Windows app, when the user double-taps `Ctrl` within `SpeedWindowMs`, then the cursor-anchored popup opens with the translated text, fits content without unwanted scrolling, and dismisses on `Esc`. | Manual / Windows UI E2E |
| `AC-02` | `[Live]` | `REQ-UX-02`, `NFR-UX-01` | Given an open Quick Popup showing an MT draft, when the user presses `R` (or clicks `✨ Refine`), then the refined text appears with a `Literal` <-> `Refined` toggle, and Copy / Replace / Pin / Open in Workspace each perform their expected action. | Manual / Windows UI E2E |
| `AC-03` | `[Live]` | `REQ-UX-03`, `REQ-UX-04`, `NFR-SEC-01` | Given a translation executed in the Workspace or Popup with history enabled, when the app restarts, then the entry persists in local `history.json`, is searchable/filterable in History, and never transmits history to any remote server. | Unit / Windows E2E |
| `AC-04` | `[Live]` | `REQ-UX-05` | Given a fullscreen 3D game or a process added to the Exclusion Shelf, when the user double-taps `Ctrl` while that window has focus, then DoubleTake suppresses the popup completely. | Manual / Windows E2E |
| `AC-05` | `[Live]` | `REQ-BYOK-01`, `REQ-BYOK-02`, `NFR-SEC-01`, `NFR-REL-01` | Given any of the 6 BYOK engines configured with keys (or a legacy `v1.0.1` `settings.json` referencing Google/Bing), when saved and reloaded, then secrets reside only in `PasswordVault`, BYOK calls bypass `doubletake-engine`, and removed engines migrate cleanly to `DoubleTake`. | Unit / Integration |
| `AC-06` | `[Target]` | `REQ-CLD-01`, `NFR-UX-02` | Given a fresh install with no Recovery Key, when launching and translating via Official Cloud, then the `5,000`-char Welcome Trial works immediately with zero login prompts, the popup shows no per-call counter, a subtle banner appears below `5,000` chars, and `0` balance prompts Top-Up or BYOK. | Windows UI E2E |
| `AC-07` | `[Target]` | `REQ-CLD-02` | Given Windows OS region set to `CN` (even while connected to a non-CN VPN), when first initialized, then Official Cloud defaults to `cn`; region can be switched while paid balance is `0`, and switching is locked once a paid pack is active. | Unit / Windows UI E2E |
| `AC-08` | `[Target]` | `REQ-CLD-03`, `REQ-CLD-04`, `NFR-UX-02` | Given Official Cloud in Settings, when selecting `Fast MT`, `Hybrid`, or `Smart LLM`, then transparent rate labels display; after a `fast` lookup, clicking `✨ Refine` attaches the refine token automatically for up to `2` free refines and handles exhaustion gracefully. | Integration / UI E2E |
| `AC-09` | `[Target]` | `REQ-CLD-05`, `NFR-REL-02` | Given a `cn` region install, when clicking Top Up and choosing WeChat Pay or Alipay, then an in-app Fluent 2 QR modal renders, polls order settlement, updates wallet balance upon verified payment, and presents a 1-click Copy Recovery Key prompt. | Integration / Manual CN Test |
| `AC-10` | `[Target]` | `REQ-CLD-06`, `NFR-SEC-02`, `NFR-REL-02` | Given a `global` MSIX Store install, when purchasing a consumable pack (and when simulating an app crash between Store purchase and server redemption), then startup auto-recovery completes server-side verification/fulfillment once and restores balance on a second PC via MS Store identity. | MS Store Sandbox E2E |
| `AC-11` | `[Target]` | `REQ-CLD-07`, `NFR-REL-01` | Given an upgrade from `v1.0.2+` to Wave 1, when opening Settings, then zero 1-Year Pass or `10/day` labels remain, Recovery Key copy/restore attaches an existing wallet accurately, and existing BYOK/history/exclusion data stays intact. | Unit / Upgrade E2E |
| `AC-12` | `[Target]` | `REQ-PKG-01`, `REQ-PKG-02` | Given both the MSIX (`runFullTrust`) Store build and the unpackaged `.exe` build installed on Windows 11, then both pass `WH_KEYBOARD_LL` hotkey capture, `PasswordVault`, and `cn` QR checkout; MSIX supports Store IAP while `.exe` degrades Store IAP gracefully without crashing. | Windows CI + Manual Packaging QA |
| `AC-13` | `[Live]` | `REQ-PKG-03` | Given the Wave 1 release PR, when auditing `README.md`, `PRIVACY.md`, and `TERMS.md`, then all three accurately document Prepaid Character Packs, regional routing, zero-retention privacy, and contain zero retired 1-Year Pass claims. | PR Review / Docs Audit |
