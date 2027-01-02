# Privacy Policy for DoubleTake

**Effective Date:** January 2, 2027  
**Last Updated:** January 2, 2027

**DoubleTake** ("we", "our", or "the application") is an open-core desktop translation utility developed by Saidi ([SaidimM/DoubleTake](https://github.com/SaidimM/DoubleTake)). DoubleTake supports two operating modes with distinct data flows: **BYOK (Direct-to-Provider)** and **Official DoubleTake Hybrid Cloud**.

---

### 1. Operating Modes & Data Flow

#### A. BYOK Mode (Custom LLM, DeepL, Baidu, Papago, Yandex, Youdao)
* **Direct Transmission:** Selected text is sent directly from your device to the translation or LLM provider you configured. No text or credentials pass through servers operated by us.
* **Credential Storage:** All user API keys are stored locally in the native Windows `PasswordVault` (Windows Credential Manager) and never written to plain-text settings files.

#### B. Official DoubleTake Hybrid Cloud Mode
* **Zero-Retention Pass-Through:** When using Official DoubleTake Hybrid Cloud, selected text is transmitted over HTTPS solely to fulfill the immediate translation or AI refinement request. **We do not log, store, cache, or retain your translation text or clipboard contents on our servers.** Every server response enforces `Cache-Control: no-store` and `X-DoubleTake-Retention: zero`.
* **Minimal Metadata Stored:** To administer the one-time `5,000`-character Welcome Trial, non-expiring Prepaid Character Packs, and tamper-resistant billing without user accounts, our server stores only:
  * Hashed anonymous identifiers (hashed local `DeviceId`, hashed Recovery Key `DT-XXXX-XXXX-XXXX`, and for Global Microsoft Store purchases, hashed opaque Microsoft Store publisher user ID),
  * Salted network IP hashes solely for anti-abuse burst and weekly trial-creation throttling,
  * Region-locked character balance and immutable numeric credit/debit ledger entries (character counts, mode, timestamps, and payment order IDs — never associated with user text),
  * Short-lived refinement token metadata storing only a one-way cryptographic hash (`SHA-256`) of the originating source text for up to 15 minutes.
* **Subprocessors (Official Commercial APIs Only):** Requests routed through Official DoubleTake Hybrid Cloud use paid commercial API tiers configured to exclude customer text from model training and human review:
  * **China region (`cn`):** NetEase Youdao Translation API v3 and Alibaba Cloud Model Studio (Qianwen / Qwen); payments settled via official WeChat Pay and Alipay.
  * **Global region (`global`):** Google Cloud Translation API v2 and Google Gemini Paid API; payments processed via Microsoft Store In-App Purchases.

---

### 2. Local Storage & Clipboard Handling

* **Clipboard Handling:** When triggered (double-tap <kbd>Ctrl</kbd>), DoubleTake reads the highlighted selection to translate it and restores clipboard state where applicable.
* **Local Translation History:** If history saving is enabled, history is stored strictly on your local disk at `%USERPROFILE%\.doubletake\history.json` and is never uploaded to our servers.
* **Recovery Keys:** Your Official Cloud Recovery Key is stored locally in native Windows `PasswordVault`.

---

### 3. Permissions & Capabilities

* **Run Full Trust (`runFullTrust`):** Required on Windows (including Microsoft Store MSIX builds) to register low-level global keyboard hooks (`WH_KEYBOARD_LL`) for double-tap <kbd>Ctrl</kbd> detection, text replacement (`SendInput`), and cursor-anchored popups.
* **Internet Access:** Required solely to transmit translation, wallet sync, and payment verification requests.

---

### 4. Children's Privacy

DoubleTake does not knowingly collect personal information from children under 13.

---

### 5. Contact & Data Requests

For privacy inquiries, wallet revocation, or deletion of anonymous device/wallet metadata records, contact:
* **Repository:** [https://github.com/SaidimM/DoubleTake](https://github.com/SaidimM/DoubleTake)
* **Developer Contact:** [https://github.com/SaidimM](https://github.com/SaidimM)
