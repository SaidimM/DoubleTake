> [Documentation Hub](../README.md) / [Requirements](./README.md) / Domain Glossary

# DoubleTake Desktop Client — Domain Glossary & Canonical Codes

**Status:** Living Baseline · **Last Updated:** 2027-01-02

## 1. Canonical Desktop & Product Terms

| Term | Definition |
| :--- | :--- |
| **Quick Popup** | Content-elastic, cursor-anchored Fluent 2 floating card triggered by double-tap `Ctrl` (`QuickPopup`). |
| **Workspace** | Full dual-pane translation view inside the main window (`MainWindow`) for longer text, history review, and settings. |
| **Official DoubleTake Cloud** | Zero-config managed hybrid engine (`doubletake-engine`) offering instant commercial MT + AI Refine + Smart LLM with zero API key setup. |
| **BYOK Engine** | Direct client-to-provider translation engine using the user's own API credentials stored in Windows `PasswordVault`. |
| **Welcome Trial** | One-time `5,000`-character free allowance granted per device on Official Cloud with zero sign-up. |
| **Prepaid Character Pack** | Non-expiring consumable balance pack locked to `cn` or `global` region (`1x` Fast MT / `0x` Refine / `0.2x` Smart LLM). |
| **Recovery Key** | Portable wallet key (`DT-XXXX-XXXX-XXXX`) auto-saved in `PasswordVault` allowing balance restore across PCs without an account. |
| **Exclusion Shelf** | User-selected list of desktop processes where DoubleTake suppresses the global double-tap `Ctrl` hotkey. |

## 2. Canonical Engine Identifiers (`ActiveEngine`)

| Engine ID | Mode | Upstream Path |
| :--- | :--- | :--- |
| `DoubleTake` | Official Cloud | `doubletake-engine` (`fast`, `hybrid`, `llm`) |
| `CustomLLM` | Direct BYOK | User-configured OpenAI-compatible API or local Ollama |
| `DeepL` | Direct BYOK | DeepL Free or Pro API |
| `Baidu` | Direct BYOK | Baidu Fanyi API |
| `Papago` | Direct BYOK | Naver Papago API |
| `Yandex` | Direct BYOK | Yandex Translate API |
| `Youdao` | Direct BYOK | NetEase Youdao direct API |

## 3. Standard Desktop Shortcuts

| Action | Default Binding |
| :--- | :--- |
| Translate highlighted text | Double-tap `Ctrl` (within `SpeedWindowMs`, default `550 ms`) |
| Trigger `✨ Refine` / toggle `Literal` <-> `Refined` | `R` (while Quick Popup is open) |
| Copy translated text | `Ctrl + C` |
| Dismiss unpinned Quick Popup | `Esc` or outside click |
| Submit translation in Workspace | `Enter` |

## 4. Packaging Variants

| Variant | Distribution Channel | Billing Capabilities |
| :--- | :--- | :--- |
| **MSIX (`runFullTrust`)** | Microsoft Store | Global: Native Microsoft Store Consumable IAP (`StoreContext`); CN: Built-in WeChat Pay / Alipay QR; All 6 BYOK engines |
| **Unpackaged `.exe`** | GitHub Releases / Direct Download | CN: Built-in WeChat Pay / Alipay QR; Global: Welcome Trial + Recovery Key restore (Wave 2: Paddle fallback); All 6 BYOK engines |
