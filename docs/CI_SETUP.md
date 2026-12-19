# Classroom Assistant — CI/CD Setup Documentation

**Workflow File:** `.github/workflows/ci.yml`  
**Last Updated:** 2026-12-06

---

## 1. Workflow Overview

| Property | Value |
|----------|-------|
| **Name** | CI |
| **File** | `.github/workflows/ci.yml` |
| **Triggers** | Push to `main`/`develop`, PR to `main`/`develop` |
| **Runner** | `windows-latest` (Windows Server 2022 with Visual Studio 2022) |
| **Timeout** | 30 minutes per job |

### Jobs

| Job | Purpose | Runs On |
|-----|---------|---------|
| `validate` | YAML syntax validation (fast feedback) | `ubuntu-latest` |
| `build-and-test` | Full build + test execution | `windows-latest` |

---

## 2. Trigger Conditions

```yaml
on:
  push:
    branches: [main, develop]
  pull_request:
    branches: [main, develop]
```

- **Push:** Runs on every push to `main` or `develop` branches
- **Pull Request:** Runs on every PR targeting `main` or `develop`
- **Manual:** Can be triggered from GitHub Actions UI ("Run workflow")

---

## 3. Required SDKs & Workloads

### .NET SDK
| Project Layer | Target Framework | Required SDK |
|---------------|------------------|--------------|
| Domain | `net8.0` | .NET 8.0+ |
| Application | `net8.0` | .NET 8.0+ |
| Infrastructure | `net8.0` | .NET 8.0+ |
| App (WinUI 3) | `net8.0-windows10.0.19041.0` | .NET 8.0+ + Windows App SDK |
| Application.Tests | `net10.0` | .NET 10.0 |
| Infrastructure.Tests | `net10.0` | .NET 10.0 |

**Workflow installs:** `.NET 10.0 SDK` (can build net8.0 and net10.0 projects)

### Windows App SDK Workload
- **Required for:** `FreeTeachClass.App` project (WinUI 3)
- **Package:** `Microsoft.WindowsAppSDK` 2.5.1
- **Workload ID:** `microsoft-windows-app-sdk`
- **Install command:** `dotnet workload install microsoft-windows-app-sdk`

> The `windows-latest` GitHub runner includes Visual Studio 2022 with Windows App SDK workloads pre-installed, but explicit installation ensures the correct version (2.5.1) is available.

---

## 4. Build & Test Commands

### Local Development Commands

```bash
# Restore all dependencies
dotnet restore FreeTeachClass.slnx

# Build all projects (Debug)
dotnet build FreeTeachClass.slnx

# Build all projects (Release)
dotnet build FreeTeachClass.slnx --configuration Release

# Run Application unit tests
dotnet test tests/FreeTeachClass.Application.Tests/FreeTeachClass.Application.Tests.csproj --no-build

# Run Infrastructure unit tests
dotnet test tests/FreeTeachClass.Infrastructure.Tests/FreeTeachClass.Infrastructure.Tests.csproj --no-build

# Run all tests
dotnet test FreeTeachClass.slnx --no-build
```

### CI Workflow Commands

```yaml
# Restore
dotnet restore FreeTeachClass.slnx

# Build (Release, no restore)
dotnet build FreeTeachClass.slnx --configuration Release --no-restore

# Test: Application layer
dotnet test tests/FreeTeachClass.Application.Tests/FreeTeachClass.Application.Tests.csproj \
  --configuration Release --no-build --verbosity normal \
  --logger "trx;LogFileName=application-tests.trx" --results-directory TestResults

# Test: Infrastructure layer
dotnet test tests/FreeTeachClass.Infrastructure.Tests/FreeTeachClass.Infrastructure.Tests.csproj \
  --configuration Release --no-build --verbosity normal \
  --logger "trx;LogFileName=infrastructure-tests.trx" --results-directory TestResults
```

---

## 5. Required Repository Configuration

### Secrets / Variables
**None required for build and test.**

The CI workflow does not require any repository secrets, API keys, or OAuth credentials. All tests use fakes/mocks and do not connect to external services.

### Branch Protection (Recommended)
Configure branch protection rules for `main`:
- Require status checks to pass before merging
- Require "Build & Test" job to pass
- Require pull request reviews
- Dismiss stale reviews on new commits

### Repository Settings
- Actions permissions: Allow GitHub Actions to run workflows
- Artifact retention: 7 days (configured in workflow)

---

## 6. Artifacts Produced

| Artifact | Contents | Retention |
|----------|----------|-----------|
| `test-results` | TRX test result files (application-tests.trx, infrastructure-tests.trx) | 7 days |
| `build-artifacts` | All `bin/Release/**/*` outputs from src/ and tests/ | 7 days |

### Viewing Test Results
1. Go to Actions → CI workflow run
2. Click "Artifacts" → Download `test-results`
3. Open `.trx` files in Visual Studio or use `dotnet test --logger trx` locally

---

## 7. Known Limitations

| Limitation | Impact | Mitigation |
|------------|--------|------------|
| **Windows-only build** | App project requires Windows App SDK workload | `windows-latest` runner used; cannot run on Linux/macOS |
| **Self-contained App** | `WindowsAppSDKSelfContained=true` increases build time/artifact size | Acceptable for CI; consider separate packaging job later |
| **Test projects on net10.0** | Requires .NET 10 SDK (preview/RC as of 2026) | Explicitly installed in workflow |
| **No code coverage** | Coverage not collected | Add `coverlet.collector` + `ReportGenerator` in future |
| **No static analysis** | No Roslyn analyzers / StyleCop / SonarCloud | Add `dotnet format` or analyzer packages in future |
| **No MSIX packaging** | `WindowsPackageType=None` | Separate Phase 0B task |

---

## 8. Troubleshooting

### Build Fails with "Windows App SDK workload not found"
```bash
# Ensure workload is installed
dotnet workload install microsoft-windows-app-sdk
dotnet workload list
```

### Tests Fail on net10.0
```bash
# Verify .NET 10 SDK is installed
dotnet --list-sdks
# Should show 10.0.x
```

### App Project Build Fails (WinUI 3)
- Ensure `TargetPlatformMinVersion` (10.0.17763.0) is supported on runner
- `windows-latest` supports Windows 10 17763+ (RS5)

### Test Discovery Finds 0 Tests
- Ensure test projects reference `Microsoft.NET.Test.Sdk`
- Ensure `[Fact]`/`[Theory]` attributes are used
- Check `IsPackable=false` in test project csproj

---

## 9. Extending the Pipeline (Future)

### Phase 0B: MSIX Packaging
```yaml
# Add to build-and-test job or separate job
- name: Pack MSIX
  run: dotnet publish src/FreeTeachClass.App/FreeTeachClass.App.csproj \
    --configuration Release --self-contained -r win-x64 \
    -p:WindowsPackageType=MSIX -p:AppxPackageSigningEnabled=false
```

### Code Coverage
```yaml
- name: Install coverlet
  run: dotnet tool install --global coverlet.console
- name: Run tests with coverage
  run: dotnet test ... --collect:"XPlat Code Coverage"
- name: Generate report
  uses: danielpalme/ReportGenerator-GitHub-Action@...
```

### Static Analysis
```yaml
- name: Run format check
  run: dotnet format --verify-no-changes
- name: Run analyzers
  run: dotnet build --configuration Release /p:RunAnalyzers=true
```

---

## 10. Verification Checklist

After workflow runs on GitHub:

- [ ] Workflow triggers on push/PR
- [ ] `validate` job passes (YAML syntax)
- [ ] `build-and-test` job runs on `windows-latest`
- [ ] .NET 10 SDK installs successfully
- [ ] Windows App SDK workload installs successfully
- [ ] `dotnet restore` completes without errors
- [ ] `dotnet build` succeeds for all 6 projects
- [ ] Application tests: 81 passed
- [ ] Infrastructure tests: 43 passed
- [ ] Test results uploaded as artifact
- [ ] Build artifacts uploaded as artifact
- [ ] Workflow completes in < 30 minutes

---

## 11. Local Validation (This Environment)

| Check | Result |
|-------|--------|
| Domain build (net8.0) | ✅ Success |
| Application build (net8.0) | ✅ Success |
| Infrastructure build (net8.0) | ✅ Success |
| App build (net8.0-windows, WinUI 3) | ✅ Success |
| Application tests (net10.0) | ✅ 81 passed |
| Infrastructure tests (net10.0) | ✅ 43 passed |
| **Total tests** | **124 passed** |

All commands executed successfully in the local environment. The workflow is ready for GitHub Actions execution.

---

*Document generated as part of Phase 0 — Step 2: CI/CD Pipeline.*