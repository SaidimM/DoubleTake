# Privacy Policy for DoubleTake

**Effective Date:** December 27, 2026  
**Last Updated:** December 27, 2026

**DoubleTake** ("we", "our", or "the application") is an open-source desktop translation utility developed by Saidi ([SaidimM/DoubleTake](https://github.com/SaidimM/DoubleTake)). DoubleTake supports two operating modes with distinct data flows: **BYOK (Direct-to-Provider)** and **Official DoubleTake Hybrid Cloud**.

---

### 1. Operating Modes & Data Flow

#### A. BYOK Mode (Custom LLM, DeepL, Baidu, Papago, Yandex, Youdao)
* **Direct Transmission:** Selected text is sent directly from your device to the translation or LLM provider you configured. No text or credentials pass through servers operated by us.
* **Credential Storage:** All user API keys are stored locally in the native Windows `PasswordVault` (Windows Credential Manager) and never written to plain-text settings files.

#### B. Official DoubleTake Hybrid Cloud Mode
* **Zero-Retention Pass-Through:** When using the DoubleTake Hybrid Cloud engine, selected text is transmitted over HTTPS to our translation proxy solely to fulfill the immediate translation or AI refinement request. **We do not log, store, or retain your translation text or clipboard contents on our servers.**
* **Minimal Metadata Stored:** To enforce daily free quotas and validate 1-Year Pass license keys (up to 3 activated devices), our server stores only:
  * A randomly generated local device identifier (`DeviceId`),
  * License key metadata (key ID, activation timestamps, device count, expiry date),
  * Numeric daily/monthly request counters (never associated with translated text).
* **Subprocessors (Official Commercial APIs Only):** Requests routed through DoubleTake Hybrid Cloud are processed via paid commercial API tiers (configured to exclude customer text from model training):
  * **China region:** NetEase Youdao Translation API and Alibaba Cloud Model Studio (Qianwen / Qwen).
  * **Global region:** Google Cloud Translation API and Google Gemini Paid API.

---

### 2. Local Storage & Clipboard Handling

* **Clipboard Handling:** When triggered (double-tap <kbd>Ctrl</kbd>), DoubleTake reads the highlighted selection in order to translate it and restores clipboard state where applicable.
* **Local Translation History:** If history saving is enabled, history is stored strictly on your local disk at `%USERPROFILE%\.doubletake\history.json` and is never uploaded to our servers.

---

### 3. Permissions & Capabilities

* **Run Full Trust (`runFullTrust`):** Required on Windows to register low-level global keyboard hooks (`WH_KEYBOARD_LL`) for double-tap <kbd>Ctrl</kbd> detection and cursor-anchored popups.
* **Internet Access:** Required solely to transmit translation and quota/license validation requests.

---

### 4. Children's Privacy

DoubleTake does not knowingly collect personal information from children under 13.

---

### 5. Contact & Questions

For privacy inquiries, license revocation, or data deletion requests (such as removing a device ID or license activation record), contact us via:
* **Repository:** [https://github.com/SaidimM/DoubleTake](https://github.com/SaidimM/DoubleTake)
* **Developer Contact:** [https://github.com/SaidimM](https://github.com/SaidimM)
