> [Documentation Hub](../README.md) / Design / Cloud Wallet & Checkout UX

# Stage 3 Design Spec: Cloud Wallet, Top-Up Checkout & Popup States

**Status:** Approved · **Covers:** `REQ-CLD-01..07`, `NFR-UX-01`, `NFR-UX-02`, `NFR-REL-02` · **RFC:** [RFC-001](../architecture/rfc-001-cloud-wallet-billing-and-msix.md)

## 1. Information Architecture & Screen Inventory

Wave 1 keeps DoubleTake's 4-surface architecture (`QuickPopup`, `Translate` Workspace, `History`, `Settings`) and adds one modal surface (`TopUpDialog`):

| Surface | Wave 1 Changes | Explicit Non-Additions |
| :--- | :--- | :--- |
| **`QuickPopup`** *(Cursor Overlay)* | Keep ultra-clean 3-row Fluent 2 card (`380–560 px`). Show **zero** per-call character counters. Add subtle 1-line `InfoBar` only when balance `< 5,000` chars or `0` (`Top Up` / `Switch to BYOK` link), plus Refine allowance tooltip (`2` free refines/call). | No balance progress bar, no upsell modal interrupting translation. |
| **`Settings -> DoubleTake Cloud Card`** | Replace legacy `Free Tier · 10/day` and `1-Year Pass License Key` panel with: (1) **Balance Summary** (`Welcome Trial` or `Prepaid Balance`, remaining standard chars + `Smart LLM` mileage hint, primary **Top Up Characters** button), (2) **Engine Mode Selector** with transparent rates, (3) **Region Selector** (editable while unpaid; read-only badge once locked), (4) **Recovery Key (`DT-XXXX-XXXX-XXXX`)** copy/attach strip, and (5) **Sync / Restore Purchases** action (`global` MSIX). | Remove all 1-Year Pass, expiry date, and 3-device limit copy. |
| **`TopUpDialog`** *(Fluent 2 `ContentDialog`)* | Region-aware modal launched from Settings or depleted-balance link. Renders **3 clean pack cards** (`100k` / `300k` / `1M` standard chars, showing `5x` Smart LLM equivalent) + region checkout step (`cn`: inline WeChat Pay / Alipay QR; `global`: native MS Store IAP button). | Never display both CN QR and Global Store IAP side-by-side on the same wallet. |

## 2. Key User Flows & Edge States

### 2.1 Primary Flows
1. **First Launch (Non-Technical User):** App starts directly in Official Cloud using Windows `HomeGeographicRegion` (`cn` or `global`) and `5,000`-char Welcome Trial. First `select -> double Ctrl` succeeds immediately with zero dialogs or login screens.
2. **`cn` In-App QR Top-Up (`TopUpDialog`):**
   - Step 1 (Select Pack): Choose `100,000` / `300,000` / `1,000,000` chars + toggle **WeChat Pay** or **Alipay** -> click **Generate QR Code**.
   - Step 2 (Scan & Poll): Render `200 × 200 px` QR on a crisp `#FFFFFF` quiet-zone card (even in Dark Mode) with pack summary, countdown timer, and subtle `ProgressRing` ("Waiting for payment confirmation...").
   - Step 3 (Settled): Immediately show green check state + updated character balance. On first paid top-up, highlight the newly issued **Recovery Key (`DT-XXXX-XXXX-XXXX`)** with a primary **Copy Recovery Key** button and clear reassurance ("Saved securely in Windows Credential Manager — copy a backup if you ever switch PCs").
3. **`global` Microsoft Store IAP (`TopUpDialog` on MSIX):**
   - Select pack -> click **Buy with Microsoft Store** -> show non-blocking `ProgressRing` while Windows native Store checkout modal completes and `doubletake-engine` verifies `/v1/billing/msstore/redeem` -> update balance and confirm completion.

### 2.2 Edge States Matrix

| State | Trigger | Required Visual & Interactive Behavior |
| :--- | :--- | :--- |
| **Low Balance** | `0 < balanceChars < 5,000` | Settings card highlights warning accent; QuickPopup footer shows a single subtle link ("Low balance · Top Up") without shifting translation text height unexpectedly. |
| **Balance Depleted (`402`)** | `balanceChars < cost` | QuickPopup displays calm inline card: *"Your Official Cloud balance is empty."* with two buttons: **Top Up Pack** (opens Settings/TopUpDialog) and **Use BYOK Engine**. |
| **Region Locked** | `regionLocked == true` | Settings Region dropdown disables cleanly with lock icon and helper text: *"Locked to China (Youdao + Qwen)"* or *"Locked to Global (Google + Gemini)"*. |
| **Refine Exhausted / Expired** | `0` refines left or `403 INVALID_REFINE_TOKEN` | `✨ Refine` button disables for the current lookup with tooltip *"2 free refines used for this translation"* (or *"Refine window expired — re-translate to refresh"*). |
| **QR Expired / Polling Timeout** | Order TTL elapses before scan | Replace QR with dimmed state + **Generate New QR** button; cancel background polling immediately when dialog closes. |
| **Unpackaged `.exe` in `global`** | `IsPackaged() == false` and `region == global` | `TopUpDialog` shows informative card: *"Microsoft Store checkout requires the Microsoft Store build of DoubleTake."* with links to **Open Microsoft Store** and **Attach Recovery Key**. |
| **Network Error / Upstream `502`/`504`** | Engine unreachable or upstream timeout | Show concise retryable error banner (*"Translation service temporarily unavailable — no characters were deducted."*). |
| **Mid-Checkout Crash Recovery** | App killed after Store payment before server sync | On next launch, background `/v1/billing/msstore/restore` finishes redemption silently and surfaces a non-intrusive toast/Settings badge (*"Previous Store purchase restored: +100,000 chars"*). |

## 3. Layout, Responsive & Text-Expansion Rules

- **Fluent 2 System Tokens:** Use `{ThemeResource LayerFillColorDefaultBrush}`, `{ThemeResource CardBackgroundFillColorDefaultBrush}`, `{ThemeResource CardStrokeColorDefaultBrush}`, `{ThemeResource TextFillColorPrimaryBrush}`, and `{ThemeResource TextFillColorSecondaryBrush}` so Light and Dark themes sync seamlessly with Windows 11.
- **Spacing & Sizing Grid:** Strictly `4 px` / `8 px` increments (`Padding="16,12"` on cards, `Spacing="8"` vertical stacks, `CornerRadius="8"` for inner cards / `CornerRadius="12"` for `QuickPopup`).
- **QuickPopup Budget:** Preserve `MinWidth="380"`, `MaxWidth="560"`, `ScrollViewer MaxHeight="360"`; any low-balance notice must stay `<= 28 px` tall.
- **`TopUpDialog` Budget:** Width `440–480 px`; 3 pack cards stacked vertically (avoiding cramped 3-column truncation); QR bitmap strictly `200 × 200 px` inside a `224 × 224 px` pure `#FFFFFF` rounded container (`CornerRadius="8"`) so cameras scan reliably in both Light and Dark themes.
- **Text-Expansion & Accessibility:** Allow `35%` horizontal growth for English vs. Chinese strings via `TextWrapping="Wrap"` on helper/error copy; maintain full keyboard focus order (`Tab`, `Enter`, `Esc`) and `>= 4.5:1` text contrast.

## 4. Canonical Copy & Glossary References

Terms follow [domain-glossary.md](../requirements/domain-glossary.md). Never expose internal IDs (`pack_100k`, `msstore_iap`, `refineToken`) directly to end users.

| UI Slot | Canonical English Copy | Notes |
| :--- | :--- | :--- |
| Primary Engine Option | `DoubleTake Cloud (Instant MT + Free AI Refine · Prepaid Packs)` | Replaces legacy `Free Daily Tier / 1-Year Pass` item |
| Mode: `fast` | `Fast MT (1x chars · Instant · Free AI Refine included)` | Default for non-technical users |
| Mode: `hybrid` | `Hybrid (1x chars · Instant MT + Auto AI Refine)` | Multi-word auto-refinement at `0x` extra cost |
| Mode: `llm` | `Smart LLM (0.2x chars · Up to 5x mileage · Min 20 chars/call)` | Clear, honest mileage framing without claiming free |
| Wallet Balance Line | `Welcome Trial · 5,000 chars left` / `Prepaid Balance · 100,000 chars` | Shown in Settings only, never ticking in QuickPopup |
| Pack Card Subtitle | `100,000 Fast MT chars (or up to 500,000 Smart LLM chars) · Never expires` | Communicates both modes in one glance |
| Recovery Key Section | `Recovery Key (Backup / Move to Another PC)` | Replaces `1-Year Pass License Key` input |
