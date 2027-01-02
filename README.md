<div align="center">

# DoubleTake 🚀
### Modern, Zero-Friction Desktop Translation Companion for Windows

[![Windows 11 Compatible](https://img.shields.io/badge/Windows%2011-Compatible-0078D4?style=flat-square&logo=windows11&logoColor=white)](https://github.com/SaidimM/DoubleTake/releases)
[![Release](https://img.shields.io/badge/Release-v1.0.2-10B981?style=flat-square&logo=github)](https://github.com/SaidimM/DoubleTake/releases/tag/v1.0.2)
[![Framework](https://img.shields.io/badge/WinUI%203-Windows%20App%20SDK%201.5-6366F1?style=flat-square)](https://learn.microsoft.com/en-us/windows/apps/winui/winui3/)
[![License](https://img.shields.io/badge/License-MIT-blue.svg?style=flat-square)](LICENSE)

<p align="center">
  <b>Highlight any text, double-tap <kbd>Ctrl</kbd>, and get instant translations right beside your cursor.</b><br>
  No browser tabs. No window switching. No heavyweight bloat.
</p>

[**Download Installer (.exe)**](https://github.com/SaidimM/DoubleTake/releases/tag/v1.0.2) • [**Key Features**](#-key-features) • [**Quick Start**](#-quick-start--installation) • [**Supported Engines**](#-2--official-hybrid-cloud--6-byok-engines)

<br><br>

<img src="assets/demo.svg" alt="DoubleTake Animated Demo" width="100%" />

<br>

---

</div>

## 💡 Why DoubleTake?

Most translation tools force you to break your workflow: copy text, alt-tab to a browser or heavy Electron app, paste, read, and alt-tab back.

**DoubleTake** was engineered as an invisible, native desktop companion that stays completely out of your way until called:

* **⚡ Zero-Friction Trigger:** Highlight text in any application (IntelliJ IDEA, VS Code, Chrome, PDF, Slack, Word, Terminal) and double-tap <kbd>Ctrl</kbd>.
* **🪟 Content-Elastic Floating UI:** The translation popup intelligently resizes to fit the exact volume of translated text—giving you zero-scroll clarity on 95% of translations.
* **🎯 100% Focused & Distraction-Free:** No OCR overhead, no chatbot clutter, and no bulky vocabulary decks. Just instant, accurate linguistic translation.
* **🛡️ Zero-Distraction Gaming Mode:** Automatically suppresses the hotkey in fullscreen 3D games and user-blacklisted software.

---

## ✨ Key Features

### 1. ⚡ Cursor-Anchored Quick Popup
* Appears immediately beside your cursor without stealing desktop prominence.
* **Auto-Language Detection:** Intelligently recognizes source languages and chooses the most appropriate target language.
* **One-Click Actions:**
  * ✨ **AI Refine (`R`):** Refine stiff literal translations, slogans, or long sentences with an LLM, and toggle cleanly between **Refined** and **Literal** drafts.
  * 📋 **Copy Translation:** Instant copy with subtle visual confirmation.
  * 🔄 **Replace Selection:** Directly replaces the highlighted text in your active editor with the translated text.
  * 📌 **Pin Window:** Keeps the popup floating for persistent reference.
  * ↗️ **Open in Workspace:** Expands into the full dual-pane translation workspace with a single click.

### 2. 🌐 Official Hybrid Cloud + 6 BYOK Engines
Use the zero-config **DoubleTake Hybrid Cloud** (official commercial APIs with a one-time `5,000`-character Welcome Trial & non-expiring Prepaid Character Packs) or bring your own API keys directly client-to-provider:

| Engine | Coverage / Strengths | Authentication |
| :--- | :--- | :--- |
| **DoubleTake Cloud (Hybrid)** | Instant commercial MT (`1x`) + free token-bound AI Refine (`R`) + Smart LLM mode (`0.2x`, up to `5x` mileage); region-locked `cn` (Youdao + Qwen) and `global` (Google Cloud + Gemini) zero-retention proxy | **5,000-Char Welcome Trial** or **Prepaid Character Packs** (CN WeChat/Alipay QR · Global MS Store IAP) |
| **Custom LLM (OpenAI-Compat)** | Direct BYOK to OpenAI, Alibaba Qwen, DeepSeek, Gemini compat, OpenRouter, or local Ollama | Base URL + Model + Optional API Key |
| **DeepL API** | Nuanced European & Japanese phrasing | DeepL API Key (Free & Pro tier) |
| **Baidu Fanyi (百度翻译)** | Chinese commercial translation API | App ID + Secret Key |
| **Naver Papago (파파고)** | South Korea conversational model | Client ID + Client Secret |
| **Yandex Translate** | Russian & CIS languages | API Key |
| **Youdao Translate (网易有道)** | Technical & academic lexicon | App Key + App Secret |

> **Note:** DoubleTake is open-core: the desktop client is MIT-licensed and supports direct BYOK with your own API keys, while Official DoubleTake Cloud connects to our zero-retention commercial Hybrid Engine (one-time `5,000`-character Welcome Trial + non-expiring Prepaid Character Packs). See [PRIVACY.md](PRIVACY.md) and [TERMS.md](TERMS.md).

### 3. 🔐 Hardware-Encrypted Credential Vault
All user API keys and secrets are encrypted directly into the native Windows `PasswordVault` (Windows Credential Manager). Credentials never touch plain text config files or external servers.

### 4. 🎮 Smart Gaming & Process Exclusions
* **Automatic Fullscreen Detection:** Intelligently recognizes true 3D exclusive/borderless games (e.g., Counter-Strike, Valorant, Apex Legends) and pauses the hotkey.
* **Visual App Exclusion Shelf:** Select specific desktop applications via an interactive process picker to prevent shortcut collisions with specialized software.

### 5. 📜 Persistent Translation History
* All translations are automatically saved locally in `%USERPROFILE%\.doubletake\history.json`.
* History survives application updates and reinstallations.
* Includes real-time search, filter by source/target language, one-click export, and animated card expand/collapse.

### 6. 💎 Windows 11 Native Aesthetic (Fluent 2)
* Full **Mica & Acrylic** backdrop materials with subtle elevation shadows.
* Harmonious light and dark themes synchronized with your Windows system preferences.
* Minimized memory footprint (~150MB active, near-zero CPU when idle).
* Native Win32 system tray integration with single-instance lifecycle management.

---

## ⌨️ Shortcuts & Gestures

| Action | Shortcut / Gesture |
| :--- | :--- |
| **Translate Highlighted Text** | Double-tap <kbd>Ctrl</kbd> |
| **AI Refine / Toggle Literal** | <kbd>R</kbd> (while popup is open) or click **Refine** |
| **Dismiss Popup** | <kbd>Esc</kbd> or click outside (unless pinned) |
| **Instant Copy Translation** | <kbd>Ctrl</kbd> + <kbd>C</kbd> or click **Copy** button |
| **Translate in Full Workspace** | <kbd>Enter</kbd> (in Workspace) |
| **Switch Primary Engine** | System Tray Right-Click ➔ Select Engine |
| **Restore / Minimize App** | Left-Click System Tray Icon |

---

## 📦 Quick Start & Installation

### Option 1: Standard Setup Wizard (Recommended)
1. Download **[`DoubleTake-Setup-v1.0.2-win-x64.exe`](https://github.com/SaidimM/DoubleTake/releases/download/v1.0.2/DoubleTake-Setup-v1.0.2-win-x64.exe)** from the [Latest Release](https://github.com/SaidimM/DoubleTake/releases/tag/v1.0.2).
2. Double-click the installer and complete the setup wizard (*Next → Finish*).
3. **No certificate import or developer mode required.** DoubleTake will automatically launch in your system tray.

### Option 2: Build from Source
1. Ensure the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) is installed on Windows.
2. Clone the repository and build:
   ```sh
   git clone https://github.com/SaidimM/DoubleTake.git
   cd DoubleTake
   dotnet build DoubleTake.sln -c Release -p:Platform=x64
   ```

---

## 🔒 Privacy & Data Ethics

* **Open-Core & Auditable:** BYOK engines call your configured provider directly from your PC. Your API keys and Official Cloud Recovery Key (`DT-XXXX-XXXX-XXXX`) are encrypted inside the native Windows `PasswordVault`.
* **Zero-Retention Hybrid Cloud:** When using DoubleTake Cloud, text is forwarded over HTTPS to official commercial APIs and never logged or persisted on our servers.
* **Local History:** Your translation history and settings are stored strictly on your local disk at `%USERPROFILE%\.doubletake\`. See [PRIVACY.md](PRIVACY.md) for full details.

---

## 🛠️ Tech Stack & Architecture

* **UI Framework:** WinUI 3 (Windows App SDK 1.5)
* **Runtime:** .NET 8 (C# 12)
* **Input Layer:** Win32 Low-Level Keyboard Hook (`WH_KEYBOARD_LL`) + `SendInput`
* **Inter-Process Control:** System-wide Named Mutex + Windows Message Subclassing (`comctl32.dll`)
* **Security:** `Windows.Security.Credentials.PasswordVault`

---

## 📄 License

Distributed under the [MIT License](LICENSE). Built with ❤️ for productive developers, writers, and multilingual professionals.
