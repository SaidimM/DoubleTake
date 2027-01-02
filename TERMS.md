# Terms of Service for DoubleTake Official Cloud

**Effective Date:** January 2, 2027  
**Last Updated:** January 2, 2027

These Terms govern your use of **Official DoubleTake Hybrid Cloud** (`doubletake-engine`). The open-source DoubleTake desktop client remains licensed separately under the [MIT License](LICENSE) and may be used independently with your own BYOK API keys.

---

### 1. Account-Free Access, Welcome Trial & Prepaid Character Packs
* **Welcome Trial:** New installations receive a one-time, non-renewing `5,000`-character trial (`1,000` characters max per request), subject to per-network anti-abuse limits.
* **Prepaid Character Packs:** Paid characters are purchased as non-expiring consumable packs (`Small`, `Medium`, `Large`) and allow up to `5,000` input characters per request.
* **No Recurring Subscriptions:** DoubleTake Official Cloud does not auto-renew or charge recurring monthly fees.

### 2. Character Metering Rules
Characters are metered from input text length (`N`):
* **Fast MT (`fast`) & Hybrid (`hybrid`):** `1x` input characters.
* **On-Demand AI Refine (`✨ Refine`):** `0x` additional characters (included free up to `2` refinements per originating `fast` translation within the short-lived refine window).
* **Standalone Smart LLM (`llm`):** `0.2x` input characters (rounded up, minimum `20`-character input floor per request).
* **No Charge on Upstream Failure:** If an upstream commercial translation provider times out or fails before returning output, zero characters are deducted.

### 3. Regional Wallet Lock & Portability
* Before your first paid purchase, you may select either **China (`cn` — Youdao + Qwen, WeChat Pay / Alipay)** or **Global (`global` — Google Cloud + Gemini, Microsoft Store IAP)**.
* Once a paid pack is credited, that wallet is permanently locked to its purchase region and routes exclusively through that region's commercial providers.
* Your wallet is identified by a portable **Recovery Key (`DT-XXXX-XXXX-XXXX`)** stored in Windows Credential Manager (and, for Global Microsoft Store installs, linked to your Microsoft Store account for cross-PC restoration). Keep a copy of your Recovery Key safe; we do not store plaintext Recovery Keys on our servers.

### 4. Payments, Refunds & Abuse Prevention
* **Global (Microsoft Store IAP):** Purchases, taxes/VAT, and refund requests are governed by Microsoft Store policies.
* **China (WeChat Pay / Alipay):** Unused character packs may be reviewed for refund within applicable consumer protection periods; verified refunds or chargebacks result in a matching ledger reversal and/or wallet revocation.
* Automated scraping, trial farming, reverse-engineering payment verification, or sharing a single key for commercial API resale is prohibited and may result in wallet revocation.

### 5. Accuracy & Liability Disclaimer
Machine translation and LLM outputs are provided "as is" for general productivity and informational use. Do not rely solely on automated translations for legal, medical, financial, or safety-critical decisions.

### 6. Brand & Trademark
The **DoubleTake** name and official cloud branding are reserved for the official application and service. Third-party provider names (Google Cloud, Gemini, Youdao, Alibaba Cloud Qwen, DeepL, Baidu, Papago, Yandex, Microsoft Store, WeChat Pay, Alipay) are referenced descriptively and belong to their respective owners.
