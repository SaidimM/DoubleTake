# DoubleTake — Product, Engine & Platform Decisions

**Date:** 2027-01-02  
**Status:** Updated — Prepaid Character Packs Baseline (Supersedes 1-Year Pass from 2026-12-27)  
**Scope:** Windows client (`SaidimM/DoubleTake`, MIT), Official Private Hybrid Backend (`/home/ubuntu/projects/doubletake-engine`), deferred macOS expansion, and legal/compliance baseline.

---

## 1. Confirmed Agreements

### 1.1 Platform Scope & Profit Gate
- **Windows only for now:** Focus on the live Windows WinUI 3 application first.
- **Dual Windows packaging:** Ship **MSIX (`runFullTrust`)** for the Microsoft Store (required for `StoreContext` IAP) alongside the existing unpackaged Inno Setup `.exe` ([installer.iss](../installer.iss)) for GitHub/direct downloads.
- **macOS deferred:** Native Swift/SwiftUI macOS app and the $99/year Apple Developer Program are deferred until the Windows platform generates at least **$99 in profit**.

### 1.2 Open-Core Split & Primary User Priority
- **Primary paying audience:** Non-technical users who will never configure cloud API keys and expect zero-config translation on install.
- **Open-source desktop client (`SaidimM/DoubleTake`, MIT License):**
  - Remains open source under the existing MIT license ([LICENSE](../LICENSE)).
  - Retains **6 Bring Your Own Key (BYOK)** engines calling upstream providers directly from the user's device (no proxying of user API keys through our server).
- **Official Hybrid Cloud (`doubletake-engine`, separate private repository):**
  - Zero-retention commercial translation proxy with a one-time **`5,000`-character Welcome Trial** and non-expiring **Prepaid Character Packs**.

### 1.3 Removal of Unofficial Free Endpoints
- Unofficial/scraped free Google Translate (`translate_a/single?client=gtx`) and Bing Translator endpoints are permanently removed from both the open-source codebase and official builds.
- Any centralized or commercial translation service uses **official commercial APIs only**.

### 1.4 Hybrid Engine Modes, Regional Routing & Smart Metering
- **Speed priority with user-configurable modes:**
  - Supported modes: `fast` (instant commercial MT), `hybrid` (instant MT + LLM refinement), and `llm` (direct streaming Smart LLM).
  - **Popup refinement UX:** Instant MT result first + manual **`✨ Refine` (`R`)** button as the zero-text-jumping default, plus optional **Auto-Refine (2+ words)** with hover-lock and `Refined` ↔ `Literal` toggle.
- **Region-locked provider routing (`cn` vs `global`):**
  - **China (`cn`):** Official **Youdao Translation API v3** (Fast MT) + **Alibaba Cloud Model Studio / Qianwen** (`qwen-mt-flash` / `qwen-plus`).
  - **Global (`global`):** Official **Google Cloud Translation v2** (Fast MT) + paid-tier **Gemini** (`gemini-3.1-flash-lite` default, configurable to `gemini-3.5-flash-lite`).
  - Default region is detected from Windows OS / Store region (`CN` -> `cn`, else `global`), switchable before first paid purchase. Paid pack balances are strictly locked to their purchase region to prevent cross-region arbitrage and preserve consistent margin ratios.
- **Character metering on one unified regional wallet:**
  - **Fast MT (`fast`):** `1x` input characters.
  - **`✨ Refine` / Hybrid Auto-Refine:** `0x` extra characters (included free, bound to a metered MT translation via a short-lived server token and capped at e.g. 2 refines/translation).
  - **Standalone Smart LLM (`llm`):** `0.2x` input characters (**5x pack stretch**), subject to a small minimum charge per request (e.g. `20` chars) to cover prompt token overhead. Standalone LLM is never unlimited/free.
- **Extensible task schema (Wave 2+ readiness):**
  - Backend request contract retains `task: "translate"` now, extensible to `"grammar"` and `"polish"` later without breaking existing contracts.

### 1.5 Monetization & Account-Free Wallet (Retires 1-Year Pass)
- **1-Year Pass retired completely:** The previously planned 365-day / `5,000 req/month` pass and `10 req/day` infinitely renewing free tier are retired before launch in favor of non-expiring **Prepaid Character Packs**.
- **No user account / password / OAuth system:**
  - **Welcome Trial (zero sign-up):** One-time **`5,000` input characters** per device (`1,000` chars/request cap + IP rate limit on new trial wallet creation).
  - **Prepaid Character Packs (non-expiring, no 3-device cap):** `Small` / `Medium` / `Large` packs (e.g., `100k` / `300k` / `1M` standard chars) priced per region at a consistent ~45%–60% worst-case gross margin ratio. Paid requests allow up to `5,000` chars/request.
- **Dual checkout feeding one SQLite (WAL) wallet ledger:**
  - **China (`cn`):** Built-in **WeChat Pay (`Native Pay v3`) + Official Alipay (`Face-to-Face`)** QR checkout modal directly inside DoubleTake (~0.6% fee; avoids Microsoft Store latency and Microsoft Account requirements in CN; works identically on Store MSIX and direct `.exe`). Recovery Key (`DT-XXXX-XXXX-XXXX`) is auto-saved to Windows `PasswordVault` with a 1-click backup prompt.
  - **Global (`global`):** **Microsoft Store Native IAP** (Developer-Managed Consumable Add-ons, 15% MoR fee covering global VAT/sales tax). Server verifies ownership and calls Microsoft Store Collection API `/collections/consume` with idempotent tracking IDs via Entra ID; balances auto-restore across reinstalls via Microsoft Store identity + backup Recovery Key.
  - *(Later fallback for unpackaged global `.exe`: Paddle web checkout.)*

### 1.6 Gated Execution Order (`engineering-workflow`)
1. **Stage 0 (Active — Gate `0->1`):** Lock Stage 0 Product Charter in `doubletake-engine/docs/product/charter.md` and sync this cross-repo decision record.
2. **Stage 1 (`Gate 1->2`):** Author Living Requirements (`REQ-*`, `NFR-*`, `AC-*`) for `doubletake-engine` covering existing Wave 0 baseline (`[Live]`) and Wave 1 Prepaid Character Packs (`[Target]`).
3. **Stage 2 (`Gate 2->3/4`):** Author Technical RFCs & ADRs for SQLite (WAL) credit ledger, character metering + refine token design, Microsoft Store Collection API fulfillment, and WeChat Pay / Alipay QR order lifecycle.
4. **Stage 3 (`Gate 3->4`):** Design WinUI 3 Top-Up dialog (CN QR modal & Global Store IAP), region confirmation, low-balance banner, and Recovery Key backup UX.
5. **Stage 4–6:** Implement backend + WinUI 3 client + MSIX Store packaging, publish updated [PRIVACY.md](../PRIVACY.md) and `TERMS.md`, complete Stage 5 QA traceability and Stage 6 ops runbooks, then launch paid packs.
6. **Deferred (Post-$99 Profit):** Native macOS Swift/SwiftUI client + $99/year Apple Developer Program notarization.

---

## 2. Recorded Reference Guidance

### 2.1 Legal & Compliance Checklist *(verify with qualified counsel before paid launch)*
1. **Upstream Terms of Service & Data Training:**
   - Official commercial APIs only on the centralized backend, on paid tiers excluding user text from model training and human review.
   - Deliver an integrated translation product rather than reselling raw API access.
2. **Privacy Policy ([PRIVACY.md](../PRIVACY.md)):**
   - Distinguish *OSS / BYOK mode* (direct client-to-provider) from *Official Hybrid Cloud mode* (anonymous wallet/ledger metadata, regional subprocessors Google/Gemini and Youdao/Alibaba Cloud, strict zero-retention pass-through with no user text logged or stored, and GDPR/CCPA/PIPL disclosures).
3. **Terms of Service (`TERMS.md`, to be created):**
   - Character metering rates (`1x` MT, `0x` Refine, `0.2x` Smart LLM), per-request character limits, regional wallet lock, non-expiring credit handling, accuracy disclaimers (legal/medical/financial), and Store/WeChat/Alipay refund rules.
4. **Payments, Store Policy & Taxes:**
   - Microsoft Store permits external commerce (0% Store fee) for non-gaming Windows desktop apps, allowing native WeChat Pay / Alipay QR in CN alongside Microsoft Store Native IAP (15% MoR fee) globally.
   - Mainland China Co., Ltd. handles official WeChat Pay v3 and Alipay F2F settlement domestically; Microsoft Store acts as Merchant of Record for Global IAP taxes/VAT.
5. **Licensing & Trademarks:**
   - Desktop client stays MIT; `doubletake-engine` stays closed-source in a separate private repository.
   - Reserve the "DoubleTake" brand for the official service; reference third-party providers descriptively.

### 2.2 Deferred macOS Reference Notes (Post-$99 Profit)
- **Stack:** Native Swift / SwiftUI (Mac available for testing).
- **Distribution:** Budget the $99/year Apple Developer Program before selling paid Mac packs (avoids Gatekeeper blocks and Accessibility permission resets on updates; direct `.dmg` cannot use StoreKit 2 and App Sandbox conflicts with `CGEventTap`).
- **Portability snapshot:** ~4,181 lines of C# in `src/DoubleTake/`; core Windows OS hooks (`GlobalHotkey.cs`, `ClipboardHelper.cs`, `TrayService.cs`, `SettingsManager.cs`, `ExclusionService.cs`, `StartupService.cs`) map to native macOS equivalents (`CGEventTap`, `NSPasteboard`/`AXUIElement`, `NSStatusItem`, Keychain, `SMAppService`).
