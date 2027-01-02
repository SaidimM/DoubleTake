> [Documentation Hub](../README.md) / Modules / Core Translation & BYOK

# Core Translation, Popup & BYOK Module

Owns the global double-tap `Ctrl` capture loop, content-elastic cursor popup, token-bound AI Refine UI, dual-pane Workspace, local History, Gaming/Process exclusions, and 6 direct BYOK engines.

| Layer | Paths / Symbols |
| :--- | :--- |
| **UI Surfaces** | [QuickPopup.xaml](../../src/DoubleTake/Views/QuickPopup.xaml), [MainWindow.xaml](../../src/DoubleTake/Views/MainWindow.xaml), [AppPickerDialog.xaml](../../src/DoubleTake/Views/AppPickerDialog.xaml) |
| **Core Services** | [TranslationService.cs](../../src/DoubleTake/Services/TranslationService.cs), [GlobalHotkey.cs](../../src/DoubleTake/Services/GlobalHotkey.cs), [ClipboardHelper.cs](../../src/DoubleTake/Helpers/ClipboardHelper.cs), [ExclusionService.cs](../../src/DoubleTake/Services/ExclusionService.cs), [HistoryService.cs](../../src/DoubleTake/Services/HistoryService.cs) |
| **Local Storage** | `%USERPROFILE%\.doubletake\history.json` · Windows `PasswordVault` (`DoubleTake_Credentials`) |

## 1. State Machine & Transitions

| Transition | Trigger | Preconditions | Side Effects |
| :--- | :--- | :--- | :--- |
| Trigger Quick Popup | Double-tap `Ctrl` (`<= SpeedWindowMs`) | Hotkey not paused, foreground app not fullscreen 3D or excluded, non-empty selection | Captures selection, opens `QuickPopup` near cursor, calls `TranslationService.TranslateDetailedAsync` |
| Cloud `fast` -> Refine Ready | `200` from `/v1/translate` (`mode=fast`) | Non-empty `Wallet.RefineToken`, `RefineUsesRemaining > 0` | Stores `_activeRefineToken` in memory (never disk); enables `✨ Refine` (`R`) |
| Free AI Refine / Toggle | Click `✨ Refine` or press `R` | `_activeRefineToken` valid (or `CustomLLM`), not already refined | Calls `/v1/refine` with `refineToken` (`0x` cost), updates `_refineUsesRemaining`, switches to `Literal` <-> `Refined` toggle |
| Low / Empty Cloud Balance | `Wallet.IsLowBalance` or `402 INSUFFICIENT_BALANCE` | Engine is `DoubleTake` | Shows subtle `<= 28 px` `LowBalanceBar` with `Top Up` link (zero ticking counter during normal use) |

## 2. UI Surfaces & Interactions

- **`QuickPopup`:** `380–560 px` content-elastic card with target language selector, quick engine switcher, Copy, Replace Selection, Pin, Open in Workspace, and `✨ Refine` (`R`).
- **Workspace & History:** Dual-pane editor in `MainWindow` plus searchable/filterable local History cards.

## 3. Hard Invariants & Rejection Matrix

| Rule / Scenario | Client Behavior | Enforcement Detail |
| :--- | :--- | :--- |
| Excluded app or fullscreen 3D game | Hotkey ignored completely | `ExclusionService` check before clipboard capture |
| `402 INSUFFICIENT_BALANCE` | Calm empty-balance guidance + `Top Up Pack` link | Parsed via `CloudWalletService.ParseError` |
| `403 INVALID_REFINE_TOKEN` or `0` uses left | Disables Refine with calm tooltip | `_refineUsesRemaining = 0`; never persists tokens to disk |
| `502`/`504 UPSTREAM_UNAVAILABLE` | Displays *"no characters were deducted"* notice | Mapped cleanly in `TranslationService` |
| Legacy removed Google/Bing setting | Auto-migrated to `DoubleTake` | `SettingsManager.LoadSettings` |

## 4. External Contracts

| Endpoint / Provider | Auth Header / Secret | Purpose |
| :--- | :--- | :--- |
| `POST /v1/translate` | `X-Device-Id`, `X-DoubleTake-Region`, optional `X-Recovery-Key` | Official Cloud `fast`, `hybrid`, `llm` translation |
| `POST /v1/refine` | Same headers + `refineToken` body field | Token-bound free (`0x`) AI refinement |
| 6 Direct BYOK Providers | Direct client-to-provider from `PasswordVault` | `CustomLLM`, `DeepL`, `Baidu`, `Papago`, `Yandex`, `Youdao` |

## 5. Jump-to-Code Map

- **Translation & Popup:** [TranslationService.cs](../../src/DoubleTake/Services/TranslationService.cs) · [QuickPopup.xaml.cs](../../src/DoubleTake/Views/QuickPopup.xaml.cs)
- **System Integration:** [GlobalHotkey.cs](../../src/DoubleTake/Services/GlobalHotkey.cs) · [ExclusionService.cs](../../src/DoubleTake/Services/ExclusionService.cs) · [SettingsManager.cs](../../src/DoubleTake/Services/SettingsManager.cs)
