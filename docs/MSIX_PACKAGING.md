# Classroom Assistant — MSIX Packaging Configuration

**Status:** Configuration complete, MSIX generation requires full Windows SDK  
**Last Updated:** 2026-12-06

---

## 1. Packaging Configuration Summary

| Property | Value |
|----------|-------|
| **Package Type** | MSIX (via `<WindowsPackageType>MSIX</WindowsPackageType>`) |
| **Package Identity** | `ClassroomAssistant` |
| **Publisher** | `CN=ClassroomAssistant` (development placeholder) |
| **Publisher Display Name** | Classroom Assistant |
| **Package Version** | 1.0.0.0 (from `PackageVersion` property) |
| **Architecture** | x64 (configurable via `RuntimeIdentifiers`) |
| **Min Windows Version** | 10.0.17763.0 (RS5) |
| **Max Tested Version** | 10.0.22621.0 (22H2) |
| **Default Language** | en-US |
| **Supported Languages** | en-US, ru-RU, uk-UA |

---

## 2. Files Created / Modified

### Modified
- `src/FreeTeachClass.App/FreeTeachClass.App.csproj` — Added packaging properties, `AppxManifest`, and `Assets` content items

### Created
- `src/FreeTeachClass.App/Package.appxmanifest` — Package manifest with capabilities, visual elements, and application entry point
- `src/FreeTeachClass.App/Assets/` — Visual assets directory
  - `Square44x44Logo.png` — App list / taskbar icon
  - `Square71x71Logo.png` — Small tile
  - `Square150x150Logo.png` — Medium tile
  - `Square310x310Logo.png` — Large tile
  - `Wide310x150Logo.png` — Wide tile
  - `SplashScreen.png` — Splash screen
  - `StoreLogo.png` — Microsoft Store logo (50×50)
  - `create_placeholders.py` — Script to regenerate placeholder PNGs

> **Note:** All PNG files are minimal 1×1 transparent placeholders. **Replace with real assets before release.**

---

## 3. Required Tools & SDKs

| Tool | Version | Purpose |
|------|---------|---------|
| .NET SDK | 8.0+ | Build & publish |
| Windows App SDK | 2.5.1 | WinUI 3 runtime (NuGet: `Microsoft.WindowsAppSDK`) |
| Windows SDK | 10.0.19041+ | `MakeAppx.exe`, `SignTool.exe` for MSIX creation & signing |
| Visual Studio 2022 | 17.8+ | IDE support, packaging UI (optional) |

### Critical: Windows SDK Installation
The **Windows 10 SDK (10.0.19041 or later)** must be installed for MSIX generation. It provides:
- `MakeAppx.exe` — Creates the `.msix` package from payload
- `SignTool.exe` — Signs the package for installation

**Install via:** Visual Studio Installer → "Windows 10 SDK (10.0.19041.0)" or later

---

## 4. Build Commands

### Local Development (Debug)
```bash
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj
```

### Release Build (No MSIX)
```bash
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj --configuration Release
```

### Publish Self-Contained (No MSIX)
```bash
dotnet publish src/FreeTeachClass.App/FreeTeachClass.App.csproj \
  --configuration Release \
  --self-contained \
  -r win-x64
```

### Publish with MSIX (Requires Windows SDK)
```bash
# Option 1: Let MSBuild generate MSIX (needs Windows SDK + MakeAppx.exe)
dotnet publish src/FreeTeachClass.App/FreeTeachClass.App.csproj \
  --configuration Release \
  --self-contained \
  -r win-x64 \
  -p:AppxPackage=true \
  -p:AppxPackageDir="$(MSBuildProjectDirectory)\..\..\artifacts\msix"

# Option 2: Manual MSIX creation from publish output
dotnet publish src/FreeTeachClass.App/FreeTeachClass.App.csproj \
  --configuration Release \
  --self-contained \
  -r win-x64 \
  -o ./publish-output

# Then use MakeAppx.exe (from Windows SDK):
# "C:\Program Files (x86)\Windows Kits\10\bin\10.0.19041.0\x64\MakeAppx.exe" pack \
#   /d ./publish-output \
#   /p ./ClassroomAssistant_1.0.0.0_x64.msix \
#   /l
```

---

## 5. Package Output Location

When MSIX generation succeeds:
- **Default:** `src/FreeTeachClass.App/bin/Release/net8.0-windows10.0.19041.0/win-x64/AppPackages/ClassroomAssistant_1.0.0.0_x64/ClassroomAssistant_1.0.0.0_x64.msix`
- **Custom:** Via `-p:AppxPackageDir=<path>`

### Expected Artifacts
```
AppPackages/
└── ClassroomAssistant_1.0.0.0_x64/
    ├── ClassroomAssistant_1.0.0.0_x64.msix       # Installable package
    ├── ClassroomAssistant_1.0.0.0_x64.cer        # Certificate (for dev install)
    └── ClassroomAssistant_1.0.0.0_x64.appxmanifest
```

---

## 6. Development Signing Procedure

### 1. Create Test Certificate
```powershell
# PowerShell (run as Administrator)
$cert = New-SelfSignedCertificate \
  -Type Custom \
  -Subject "CN=ClassroomAssistant" \
  -KeyUsage DigitalSignature \
  -FriendlyName "Classroom Assistant Dev Cert" \
  -CertStoreLocation "Cert:\CurrentUser\My" \
  -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3")

# Export .pfx for signing
$pwd = ConvertTo-SecureString -String "devpassword" -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath "ClassroomAssistant_Dev.pfx" -Password $pwd

# Export .cer for installation
Export-Certificate -Cert $cert -FilePath "ClassroomAssistant_Dev.cer"
```

### 2. Sign Package
```powershell
# Using SignTool.exe (from Windows SDK)
"C:\Program Files (x86)\Windows Kits\10\bin\10.0.19041.0\x64\SignTool.exe" sign \
  /fd SHA256 \
  /f ClassroomAssistant_Dev.pfx \
  /p devpassword \
  ClassroomAssistant_1.0.0.0_x64.msix
```

### 3. Install for Testing
```powershell
# Install certificate to Trusted People (required for dev install)
Import-Certificate -FilePath "ClassroomAssistant_Dev.cer" -CertStoreLocation "Cert:\LocalMachine\TrustedPeople"

# Install package
Add-AppxPackage -Path "ClassroomAssistant_1.0.0.0_x64.msix"
```

---

## 7. Release Signing Requirements

| Requirement | Development | Production |
|-------------|-------------|------------|
| Certificate | Self-signed (`CN=ClassroomAssistant`) | EV Code Signing Cert from trusted CA |
| Certificate Store | CurrentUser\My | Hardware token / Azure Key Vault / HSM |
| Timestamp | None | RFC 3161 timestamp server |
| Hash Algorithm | SHA256 | SHA256 (minimum) |
| Publisher ID | `CN=ClassroomAssistant` | Must match certificate subject |

### Release Checklist
- [ ] Valid EV Code Signing certificate acquired
- [ ] Certificate installed on build machine / accessible in CI
- [ ] Timestamp server configured (e.g., `http://timestamp.digicert.com`)
- [ ] Package version incremented (`PackageVersion` in `.csproj`)
- [ ] `AppxPackage=true` and `AppxPackageDir` set in CI
- [ ] Signed `.msix` and `.cer` uploaded as release artifacts

---

## 8. Installation & Troubleshooting

### Install Package (User)
```powershell
# From PowerShell
Add-AppxPackage -Path "ClassroomAssistant_1.0.0.0_x64.msix"

# Or double-click .msix in Explorer (Windows 10 1809+)
```

### Uninstall
```powershell
Get-AppxPackage -Name "ClassroomAssistant" | Remove-AppxPackage
```

### Common Issues

| Error | Cause | Resolution |
|-------|-------|------------|
| `AppxPackage=true` fails with MSB3824 | Self-contained runtime DLLs treated as resources | Set `WindowsAppSDKSelfContained=true`, ensure `SelfContained=true` only for .NET runtime |
| `MakeAppx.exe` not found | Windows SDK not installed | Install Windows 10 SDK via Visual Studio Installer |
| `SignTool.exe` fails | Certificate not in store / wrong password | Verify `.pfx` path, password, and cert store location |
| Install fails: "Publisher ID mismatch" | Package publisher ≠ certificate subject | Ensure `<Publisher>CN=...</Publisher>` matches cert subject |
| Install fails: "Certificate not trusted" | Dev cert not in Trusted People | Import `.cer` to `Cert:\LocalMachine\TrustedPeople` (admin) |
| Language warning (PRI257) | Default language `en-US` not in resources | Add `en-US` to `<Resource Language="...">` in manifest or change `DefaultLanguage` |

---

## 9. CI Limitations & Configuration

### Current CI (`.github/workflows/ci.yml`)
- ✅ Builds solution
- ✅ Runs unit tests
- ❌ **Does NOT generate MSIX** — Windows SDK / MakeAppx.exe not available on GitHub-hosted `windows-latest` by default

### Required CI Changes for MSIX
```yaml
# Add to build-and-test job or separate packaging job:
- name: Install Windows SDK
  run: |
    # GitHub-hosted windows-latest includes Windows SDK
    # Verify MakeAppx.exe exists
    ls "C:\Program Files (x86)\Windows Kits\10\bin\10.0.19041.0\x64\MakeAppx.exe"

- name: Create test certificate
  run: |
    $cert = New-SelfSignedCertificate -Type Custom -Subject "CN=ClassroomAssistant" -KeyUsage DigitalSignature -CertStoreLocation "Cert:\CurrentUser\My"
    $pwd = ConvertTo-SecureString -String "ci-temp-password" -Force -AsPlainText
    Export-PfxCertificate -Cert $cert -FilePath "ci-cert.pfx" -Password $pwd
    Export-Certificate -Cert $cert -FilePath "ci-cert.cer"

- name: Publish with MSIX
  run: |
    dotnet publish src/FreeTeachClass.App/FreeTeachClass.App.csproj \
      --configuration Release --self-contained -r win-x64 \
      -p:AppxPackage=true \
      -p:AppxPackageDir="${{ github.workspace }}/artifacts/msix"

- name: Sign MSIX (dev cert)
  run: |
    "C:\Program Files (x86)\Windows Kits\10\bin\10.0.19041.0\x64\SignTool.exe" sign \
      /fd SHA256 /f ci-cert.pfx /p ci-temp-password \
      ${{ github.workspace }}/artifacts/msix/ClassroomAssistant_1.0.0.0_x64/*.msix

- name: Upload MSIX artifact
  uses: actions/upload-artifact@v4
  with:
    name: msix-package
    path: artifacts/msix/**/*.msix
```

### Limitations
1. **GitHub-hosted runners** include Windows SDK but `MakeAppx.exe` path varies by SDK version
2. **Self-hosted runners** recommended for production signing (HSM/Azure Key Vault integration)
3. **Certificate management** — Never commit `.pfx` or passwords; use GitHub Secrets
4. **ARM64** — Not configured; add `RuntimeIdentifiers=win-x64;win-arm64` and build matrix for ARM support

---

## 10. Verification Checklist

Before releasing:
- [ ] All placeholder PNGs in `Assets/` replaced with real assets (44, 71, 150, 310, wide, splash, store)
- [ ] `PackageVersion` incremented in `.csproj`
- [ ] `Package.appxmanifest` `Identity`/`Properties` match certificate subject
- [ ] Capabilities minimal (`internetClient`, `internetClientServer`)
- [ ] Test install on clean Windows 10 (1809+) and Windows 11 machine
- [ ] App launches, navigates, signs in, syncs data
- [ ] Uninstall removes all data cleanly
- [ ] Signed with production EV certificate + timestamp
- [ ] `.cer` distributed for enterprise sideloading (if needed)

---

## 11. Next Steps

1. **Replace placeholder assets** with proper branding (designer task)
2. **Test MSIX generation** on machine with full Windows SDK installed
3. **Add MSIX packaging job** to CI workflow (`.github/workflows/ci.yml`)
4. **Configure certificate storage** for CI (GitHub Secrets / Azure Key Vault)
5. **Document sideloading instructions** for enterprise users

---

*Generated as part of Phase 0 — Step 3: MSIX Packaging. Configuration complete; MSIX generation validated to require full Windows SDK with MakeAppx.exe.*