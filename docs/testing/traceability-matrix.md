> [Documentation Hub](../README.md) / Testing / QA Traceability Matrix

# Stage 5: Desktop Client Requirements-to-Test Traceability Matrix

**Status:** Wave 1 Code & Docs Implemented (Windows Build & Store Sandbox QA Pending) · **Last Updated:** 2027-01-02

*(Note: WinUI 3 `.csproj` compilation and Microsoft Store Sandbox tests execute on Windows 11 / GitHub Actions `windows-latest`, not on Linux hosts.)*

| REQ / NFR ID | AC ID | Status | Implementation / Verification Target | Manual / Windows Gate |
| :--- | :--- | :--- | :--- | :--- |
| `REQ-UX-01`, `REQ-UX-02`, `NFR-PERF-01` | `AC-01` | `[Live]` | `GlobalHotkey.cs`, `QuickPopup.xaml.cs` | Windows 11 double-tap `Ctrl` popup & `Esc` dismiss |
| `REQ-UX-02`, `NFR-UX-01` | `AC-02` | `[Live]` | `QuickPopup.xaml.cs` | `R` refine toggle, Copy, Replace, Pin, Workspace |
| `REQ-UX-03`, `REQ-UX-04`, `NFR-SEC-01` | `AC-03` | `[Live]` | `MainWindow.xaml.cs`, `HistoryService.cs` | Restart persistence of local `history.json` |
| `REQ-UX-05` | `AC-04` | `[Live]` | `ExclusionService.cs`, `AppPickerDialog.xaml.cs` | Fullscreen 3D game & blacklisted process suppression |
| `REQ-BYOK-01`, `REQ-BYOK-02`, `NFR-SEC-01`, `NFR-REL-01` | `AC-05` | `[Live]` | `SettingsManager.cs`, `TranslationService.cs` | `PasswordVault` storage + `v1.0.x` migration check |
| `REQ-CLD-01`, `NFR-UX-02` | `AC-06` | `[Target]` | `QuickPopup.xaml.cs`, `MainWindow.xaml.cs` | Verify `5,000`-char trial, zero-counter popup, `<5k` banner, `0` prompt |
| `REQ-CLD-02` | `AC-07` | `[Target]` | `PackageIdentityHelper.cs`, `CloudWalletService.cs` | Verify `HomeGeographicRegion == CN` under VPN + post-pay lock |
| `REQ-CLD-03`, `REQ-CLD-04`, `NFR-UX-02` | `AC-08` | `[Target]` | `MainWindow.xaml`, `QuickPopup.xaml.cs`, `TranslationService.cs` | Verify mode rates & 2-use token-bound free Refine exhaustion |
| `REQ-CLD-05`, `NFR-REL-02` | `AC-09` | `[Target]` | `TopUpDialog.xaml.cs`, `CloudWalletService.cs` | CN WeChat/Alipay QR render, 2s poll, cancel cleanup, Recovery Key copy |
| `REQ-CLD-06`, `NFR-SEC-02`, `NFR-REL-02` | `AC-10` | `[Target]` | `MsStoreIapService.cs`, `MainWindow.xaml.cs` | MS Store Sandbox purchase, mid-flight crash auto-recovery, PC2 restore |
| `REQ-CLD-07`, `NFR-REL-01` | `AC-11` | `[Target]` | `SettingsManager.cs`, `MainWindow.xaml` | Zero 1-Year Pass UI, Recovery Key attach, vault secret migration |
| `REQ-PKG-01`, `REQ-PKG-02` | `AC-12` | `[Target]` | `DoubleTake.csproj`, `Package.appxmanifest`, `installer.iss` | Build & test both `-p:BuildVariant=StoreMsix` and `UnpackagedExe` on Windows 11 |
| `REQ-PKG-03` | `AC-13` | `[Live]` | `README.md`, `PRIVACY.md`, `TERMS.md`, `scripts/check-docs.mjs` | Passed local `node scripts/check-docs.mjs` & legacy-reference audit |
