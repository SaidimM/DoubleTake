> [Documentation Hub](../README.md) / Product / Stage 0 — Product Charter

# Stage 0: DoubleTake Desktop Client Product Charter

**Status:** Approved Baseline · **Last Updated:** 2027-01-02 · **Baseline Version:** `v1.0.2` · **Tier:** L (Full Gated Baseline)

## 1. Vision, Problem Statement & Positioning

### Problem / Jobs-to-be-Done (JTBD)
Desktop readers, students, developers, and office workers constantly encounter foreign terms, idioms, slogans, and sentences inside browsers, PDFs, IDEs, and chat apps. Existing translation tools break flow in three ways:
- **Context Switching:** Copying text, alt-tabbing to a web translator, pasting, reading, and returning disrupts reading and writing momentum.
- **Setup Friction for Non-Technical Users:** Open-source utilities that rely solely on Bring Your Own Key (BYOK) force users to register cloud billing accounts and manage API keys.
- **Bloated or Subscription-Heavy Apps:** Heavy Electron wrappers, unwanted OCR/chatbot clutter, and recurring monthly subscriptions create friction for a lightweight lookup tool.

**DoubleTake** solves this as an invisible, native Windows 11 (WinUI 3 / Fluent 2) companion: highlight any text, double-tap `Ctrl`, and receive an instant cursor-anchored translation with optional on-demand AI refinement—powered out of the box by **Official DoubleTake Hybrid Cloud** (`doubletake-engine`, zero-config `5,000`-char Welcome Trial + non-expiring Prepaid Character Packs) while preserving **6 direct BYOK engines** for power users.

### Product Identity & Boundaries
- **What DoubleTake Desktop Client IS:**
  - A native WinUI 3 / .NET 8 desktop companion (`select -> double Ctrl -> cursor popup`) plus a lightweight dual-pane Workspace, searchable local History, Gaming/App Exclusions, and native Windows `PasswordVault` secret storage.
  - An open-core MIT client supporting both zero-config Official DoubleTake Cloud (region-aware top-up UX for CN and Global) and 6 direct client-to-provider BYOK engines.
- **What DoubleTake Desktop Client IS NOT:**
  - **Not the Translation Proxy or Billing Ledger:** Upstream commercial API calls, wallet balances, character metering, and payment verification live exclusively in the private `doubletake-engine` repository.
  - **Not a Suite of Unrelated Tools:** No screen OCR clutter, no general-purpose AI chatbot sidebar, and no flashcard/vocabulary-deck bloat.
  - **Not a User Account App:** No login screen, password flow, or cloud-synced history; translation history remains strictly local on disk (`%USERPROFILE%\.doubletake\history.json`).

## 2. Target Market & Personas

| Persona | Role / Segment | Core Jobs-to-be-Done | Key Constraints / Risks |
| :--- | :--- | :--- | :--- |
| **Non-Technical Windows User (`cn` / `global`)** | Primary audience: office workers, students, researchers, everyday readers who never touch API keys | Highlight text in any app, double-tap `Ctrl`, read or copy/replace instantly; buy a non-expiring character pack in seconds when the `5,000`-char Welcome Trial runs out | Zero tolerance for API key setup or slow/broken checkouts; wants clean popup with zero meter anxiety |
| **Bilingual Writer & Editor** | Professionals reading/writing emails, specs, slogans, and technical docs | Get instant Fast MT first, then tap `✨ Refine` (`R`) for natural phrasing or switch to Smart LLM mode (`0.2x` pack stretch) | Dislikes jumping text in the popup; relies on `Literal` <-> `Refined` toggle and instant `Replace Selection` |
| **Developer / Power User (BYOK)** | Engineers using VS Code, terminals, IDEs, or local Ollama | Configure direct BYOK keys (OpenAI-compat, Ollama, DeepL, Baidu, Papago, Yandex, Youdao) with zero server proxy and automatic fullscreen game/app exclusions | Demands native low memory footprint, encrypted local `PasswordVault` storage, and auditable MIT source |

## 3. Whole-Product Capability Map Across Waves

| Capability Domain | Wave 0 (Live Code Baseline `v1.0.2+`) | Wave 1 (Active Target — Prepaid Packs & Store Release) | Wave 2+ (Deferred / Pull-Driven) |
| :--- | :--- | :--- | :--- |
| **Quick Popup & Workspace** | `WH_KEYBOARD_LL` double-tap `Ctrl`, content-elastic cursor popup, `✨ Refine` (`R`), `Literal` <-> `Refined` toggle, Copy, Replace, Pin, dual-pane Workspace, local History | Clean popup (no per-call meter clutter), subtle low-balance banner (`<5,000` chars), engine selector showing transparent rates (`Fast MT 1x` + free Refine, `Smart LLM 0.2x`), refine-token integration | `grammar` & `polish` UI actions, Pro LLM tier selector (`3x`), customizable hotkey |
| **Official Cloud Wallet & Region UX** | Legacy device-based `10/day` UI and 1-Year Pass License Key input in `MainWindow` | **Remove 1-Year Pass UI**; display Welcome Trial (`5,000` chars) & non-expiring Prepaid Character balance; auto-detect default region (`HomeGeographicRegion == CN` -> `cn`, else `global`), switchable before first paid pack; Recovery Key (`DT-XXXX-XXXX-XXXX`) copy/restore flow | Multi-wallet or accountless cross-platform sync |
| **In-App Top-Up Checkout** | None (manual license key entry only) | **`cn`:** Native Fluent 2 **WeChat Pay + Alipay QR** modal with live order polling & post-payment Recovery Key prompt.<br>**`global`:** **Microsoft Store Native IAP** (`StoreContext` Developer-Managed Consumables + server-side redemption & crash-safe auto-recovery) | Paddle web checkout fallback for unpackaged global `.exe` |
| **BYOK Engines & System Integration** | 6 direct BYOK engines (OpenAI-compat/Ollama, DeepL, Baidu, Papago, Yandex, Youdao), `PasswordVault`, fullscreen game detection, process exclusion picker, system tray | Maintain 100% parity for all 6 BYOK engines and local `PasswordVault` storage; seamless settings migration from legacy `v1.0.x` configs | Additional BYOK providers if requested |
| **Packaging, Distribution & Privacy** | Unpackaged Inno Setup `.exe` (`installer.iss`), `PRIVACY.md` (legacy 1-Year Pass copy) | Dual Windows builds: **MSIX (`runFullTrust`)** for Microsoft Store + unpackaged `.exe` for GitHub; update `README.md`, `PRIVACY.md`, and add `TERMS.md` in the shipping PR | Native Swift/SwiftUI macOS client + notarized `.dmg` (gated on `>=$99` Windows profit) |

## 4. Packaging, UX & Delivery Strategy

- **Target Stack:** WinUI 3 (Windows App SDK), .NET 8 (C# 12), Win32 `WH_KEYBOARD_LL` + `SendInput`, Windows `PasswordVault`, Fluent 2 (`Mica` / `Acrylic`, light/dark theme sync).
- **Dual Windows Distribution:**
  - **Microsoft Store (MSIX with `runFullTrust`):** Primary distribution for non-technical users; enables `Windows.Services.Store.StoreContext` for Global native consumable IAP and automatic updates while supporting external WeChat Pay / Alipay QR commerce in Mainland China.
  - **Direct Installer (`.exe` via `installer.iss`):** Continues serving GitHub users and Mainland China direct downloads with built-in WeChat Pay / Alipay QR and all 6 BYOK engines.
- **Zero-Friction & Zero-Anxiety UX:** Never gate first launch behind a login or API key prompt; keep the cursor popup uncluttered by placing balance details and top-up packs inside Settings (with a single unobtrusive low-balance banner when balance is near empty).
- **Same-PR Truthfulness:** Keep public `README.md`, `PRIVACY.md`, and `TERMS.md` synchronized with live shipped client behavior—do not advertise Wave 1 Prepaid Packs or Store IAP in `README.md` until the shipping PR lands.
- **Release & Git Discipline:** Follow `git-workflow`—short-lived branches, English Conventional Commits, local verification, and immutable `vX.Y.Z` tags only on explicit release authorization.

## 5. Explicit Non-Goals

The following are explicitly out of scope for Wave 1:
1. **No 1-Year Pass or Subscription UI:** All 1-Year Pass activation/expiry UI is retired and replaced by Prepaid Character Packs.
2. **No Unofficial or Scraped Translation Engines:** Free scraped Google/Bing integrations remain permanently excluded.
3. **No User Accounts or Cloud History Sync:** No login screens, email collection, or remote history storage.
4. **No Bundled Offline NMT Models:** Avoid 100–500MB per-language-pair installer bloat; local inference remains available via BYOK Ollama.
5. **No macOS Client Before Profit Gate:** macOS development stays deferred until Windows clears `$99` in net profit.
6. **No OCR, Screenshot Capture, or Chatbot Clutter:** Preserve the single-purpose `select -> double Ctrl -> popup` identity.

## 6. Measurable Wave Exit Criteria

| Wave | Exit Gate / Measurable Target |
| :--- | :--- |
| **Stage Gates (`0 -> 1 -> 2 -> 3`)** | 1. User approves Stage 0 Charter (`Gate 0->1`), Stage 1 Living Requirements (`Gate 1->2`), Stage 2 Client Architecture/Integration RFC (`Gate 2->3`), and Stage 3 Top-Up / Region / Recovery UX Spec (`Gate 3->4`).<br>2. All Stage 0–3 docs are 100% English, within line budgets, and pass vault checks. |
| **Wave 1 (Prepaid Packs & Store Release)** | 1. Legacy 1-Year Pass UI removed; `5,000`-char Welcome Trial, engine metering selector (`1x` MT + free Refine / `0.2x` Smart LLM), region selection, CN WeChat/Alipay QR modal, and Global MS Store consumable IAP work end-to-end against `doubletake-engine`.<br>2. MSIX (`runFullTrust`) package passes Microsoft Store certification without breaking `WH_KEYBOARD_LL` hotkey capture or `PasswordVault`.<br>3. Stage 1 `[Target]` -> `[Live]`, Stage 4 as-built cards, Stage 5 QA matrix, `README.md`, `PRIVACY.md`, and `TERMS.md` are synced in the shipping PRs. |
