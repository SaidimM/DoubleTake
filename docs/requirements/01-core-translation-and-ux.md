> [Documentation Hub](../README.md) / [Requirements](./README.md) / Core Translation & UX

# 01. Core Translation, Desktop UX & BYOK Requirements

**ID Prefix:** `REQ-UX-*`, `REQ-BYOK-*` · **As-Built Cards:** [core-translation-and-byok.md](../modules/core-translation-and-byok.md)

## 1. Capability Overview & Boundaries

This domain defines the core desktop translation interaction loop (`select -> double Ctrl -> popup`), Workspace, local History, system integration, and direct BYOK engine capabilities. Official Cloud wallet balances, regional top-up checkouts, and Store packaging are owned by [02-cloud-wallet-and-packaging.md](./02-cloud-wallet-and-packaging.md).

## 2. Core Translation & Desktop UX (`REQ-UX-*`)

### `REQ-UX-01` `[Live]` — Global Double-Tap `Ctrl` Trigger & Selection Capture
- **Actor:** Any Windows desktop user working inside browsers, PDFs, IDEs, chat apps, or office editors.
- **Behavior:** Detect a rapid double-tap of `Ctrl` within a user-configurable speed window (default `550 ms`), capture the currently highlighted text without losing focus from the user's mental flow, and invoke the active translation engine.
- **Invariants & Rejections:** Ignore triggers when the hotkey is paused, when no text is selected, or when the foreground app is excluded (`REQ-UX-05`). Never require switching windows or manually copying text first.
- **Verified By:** `AC-01`.

### `REQ-UX-02` `[Live]` — Content-Elastic Cursor-Anchored Quick Popup
- **Actor:** Desktop user invoking a quick translation.
- **Behavior:** Display a compact Fluent 2 floating popup near the cursor (or configured anchor) that elastically sizes to fit the translated output without vertical scrolling for typical lookups. Support smart bidirectional target-language detection (`DefaultTargetLang`, `SecondaryTargetLang`, and MRU language list) and provide single-action controls for:
  - `✨ Refine` (`R`) and `Literal` <-> `Refined` draft toggle,
  - `Copy` (`Ctrl+C`) with subtle visual confirmation,
  - `Replace Selection` in the originating editor,
  - `Pin` to keep the card visible, and
  - `Open in Workspace` to expand into full editing mode.
- **Invariants & Rejections:** Dismiss cleanly on `Esc` or outside click unless pinned. Never jump or overwrite already-displayed literal text unexpectedly while the user is reading.
- **Verified By:** `AC-01`, `AC-02`.

### `REQ-UX-03` `[Live]` — Dual-Pane Translation Workspace
- **Actor:** User translating longer paragraphs, comparing phrasing, or switching engines manually.
- **Behavior:** Provide a full desktop main window with source/target language selectors, language swap, source input with character count, translated output, `✨ Refine` action, engine selection, and navigation to History and Settings.
- **Invariants & Rejections:** Pressing `Enter` (or the translate button) submits cleanly; empty inputs do not fire network requests.
- **Verified By:** `AC-03`.

### `REQ-UX-04` `[Live]` — Local Searchable Translation History
- **Actor:** Desktop user reviewing past lookups.
- **Behavior:** Persist translations locally on disk (`%USERPROFILE%\.doubletake\history.json`) across sessions and updates when history saving is enabled. Support real-time search, source/target language filtering, expandable cards, one-click copy, export, and clearing history.
- **Invariants & Rejections:** History must remain strictly local on the user's device and never sync to remote servers.
- **Verified By:** `AC-03`.

### `REQ-UX-05` `[Live]` — Smart Gaming Mode, App Exclusions & System Tray Lifecycle
- **Actor:** User running fullscreen 3D games or hotkey-sensitive desktop apps.
- **Behavior:** Automatically suppress the global hotkey during fullscreen 3D applications when enabled, provide an interactive running-process picker to blacklist specific executables, run quietly in the Windows system tray with quick engine switching and pause/resume controls, enforce single-instance startup, and support optional launch at Windows startup.
- **Invariants & Rejections:** Excluded apps and fullscreen games must never be interrupted by accidental popup focus steals.
- **Verified By:** `AC-04`.

### `REQ-UX-06` `[Deferred]` — Writing Polish & Grammar Workspace Actions
- **Actor:** Paying user in Wave 2+.
- **Behavior:** Surface dedicated `Grammar Fix` and `Tone Polish` actions inside the popup and Workspace backed by `doubletake-engine` Wave 2 tasks.
- **Invariants & Rejections:** Must not clutter the Wave 1 quick popup before Wave 2 design sign-off.
- **Verified By:** Deferred to Wave 2 acceptance suite.

## 3. Direct BYOK Engines & Secret Storage (`REQ-BYOK-*`)

### `REQ-BYOK-01` `[Live]` — Six Direct Client-to-Provider BYOK Engines
- **Actor:** Developer or power user configuring personal API credentials or local models.
- **Behavior:** Support direct client-to-provider translation (never proxied through `doubletake-engine`) across six engines:
  1. `CustomLLM` (OpenAI-compatible endpoints including OpenAI, Alibaba Qwen, DeepSeek, Gemini-compat, OpenRouter, and local Ollama),
  2. `DeepL` (Free & Pro tiers),
  3. `Baidu` Fanyi,
  4. `Papago`,
  5. `Yandex`, and
  6. `Youdao` direct API.
- **Invariants & Rejections:** Unofficial/scraped Google Translate and Bing endpoints must remain permanently absent; legacy `v1.0.x` settings referencing removed engines must migrate automatically to `DoubleTake` Official Cloud on startup.
- **Verified By:** `AC-05`.

### `REQ-BYOK-02` `[Live]` — Hardware-Encrypted Local Credential Vault
- **Actor:** Any user saving BYOK API keys or an Official Cloud Recovery Key.
- **Behavior:** Store all API keys, secrets, and Recovery Keys strictly in native Windows Credential Manager (`PasswordVault`), keeping them excluded from plain-text `settings.json` files.
- **Invariants & Rejections:** No secret value may ever be written to `settings.json`, `history.json`, or debug logs.
- **Verified By:** `AC-05`.
