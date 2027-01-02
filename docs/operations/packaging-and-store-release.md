> [Documentation Hub](../README.md) / Operations / Packaging & Microsoft Store Release Runbook

# Stage 6: Dual Windows Packaging (MSIX & `.exe`) and Store Submission Runbook

**Status:** Wave 1 Baseline · **Last Updated:** 2027-01-02

## 1. Dual Build Commands (Windows 11 / `windows-latest`)

Both variants build from [DoubleTake.csproj](../../src/DoubleTake/DoubleTake.csproj):

### A. Unpackaged Direct Installer (`.exe` — GitHub Releases & CN Direct)
```powershell
dotnet publish src\DoubleTake\DoubleTake.csproj -c Release -r win-x64 -p:BuildVariant=UnpackagedExe -p:Platform=x64
iscc installer.iss
```
- Preserves all 6 BYOK engines, Official Cloud Welcome Trial, Recovery Key attach, and CN WeChat Pay / Alipay QR checkout.
- `PackageIdentityHelper.IsPackaged()` returns `false`, safely bypassing `StoreContext` calls.

### B. Microsoft Store MSIX Package (`runFullTrust`)
1. Update `Package.appxmanifest` `<Identity Name="..." Publisher="..." />` to the official values assigned in Microsoft Partner Center.
2. Build the signed Store bundle:
```powershell
dotnet publish src\DoubleTake\DoubleTake.csproj -c Release -r win-x64 -p:BuildVariant=StoreMsix -p:Platform=x64 -p:GenerateAppxPackageOnBuild=true
```
3. Verify the MSIX locally on Windows 11: double-tap `Ctrl` (`WH_KEYBOARD_LL`), `SendInput` Replace Selection, `PasswordVault` persistence, and `PackageIdentityHelper.IsPackaged() == true`.

## 2. Microsoft Partner Center Consumable Add-On Setup

1. Create three **Developer-Managed Consumable** add-ons under the DoubleTake app in Partner Center (`pack_100k`, `pack_300k`, `pack_1m`) and copy their Store Product IDs into `doubletake-engine` `.env` (`MS_STORE_SKU_100K`, `MS_STORE_SKU_300K`, `MS_STORE_SKU_1M`).
2. Configure Microsoft Entra ID B2B credentials (`MS_TENANT_ID`, `MS_CLIENT_ID`, `MS_CLIENT_SECRET`) in Partner Center -> User Management -> Azure AD applications so `doubletake-engine` can call `collections.mp.microsoft.com`.
3. Include a brief Store Certification note explaining `runFullTrust`: required for Win32 global shortcut (`WH_KEYBOARD_LL`) and clipboard selection capture across desktop apps (standard for desktop productivity utilities).
4. Note external commerce policy: Microsoft Store permits external WeChat Pay / Alipay QR checkout (0% Store fee) for non-gaming Windows desktop apps in Mainland China alongside native Microsoft Store IAP globally.

## 3. Pre-Release Smoke Checklist

- Verify `node scripts/check-docs.mjs` passes cleanly.
- Run Windows Sandbox test of `AC-06` through `AC-12` (including simulated crash recovery via `MsStoreIapService.RestoreAndSyncAsync`).
- Tag immutable `vX.Y.Z` only upon explicit release authorization (`git-workflow`).
