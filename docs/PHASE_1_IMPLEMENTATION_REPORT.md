# Phase 1 Implementation Report — Functional Cleanup

**Project:** FreeTeachClass (Beta branch)
**Phase:** 1 — Functional Cleanup
**Date:** 2026-12-16
**Status:** Implemented and verified (build + automated tests). Live runtime/Google verification **not** performed.
**Baseline reference:** `docs/PHASE_0_IMPLEMENTATION_REPORT.md` (112 Application / 47 Infrastructure / 159 total passed; Release x64 build 0 warnings, 0 errors).

---

## 1. Summary of Changes

Phase 1 stabilized existing Beta functionality without starting the visual redesign:

| Area | Change |
|---|---|
| Dashboard | Removed the three obsolete "Coming soon" placeholder cards (AI / XP / Planner) and their 6 unused resource keys. Real Dashboard content (greeting, counts, nearest deadline, "Today" list) preserved. |
| Theme | Theme restoration wired into startup via a new pure `ThemePreference` parser and a merge-safe `UiSettingsFile` preferences store; `SettingsViewModel` no longer overwrites the saved theme during initialization. |
| Plan navigation | Assignment cards on the Plan page now bind an in-app `OpenCommand` (`HyperlinkButton` → assignment detail page); the validated external Classroom link remains as a secondary action. |
| Link validation | Introduced shared `ExternalLinkResolver` for non-Classroom external links (materials, submission attachments, lesson links, linkified text, link edit dialog, submission link validation). `ClassroomLinkResolver` remains the **only** validator of official Classroom `alternateLink` values — its Phase 0 policy was not weakened. |
| Diagnostics | Removed the temporary diagnostic block and `_loaderError` state from `L.cs` (confirmed to have no call sites); public localization API (`T`, `F`, `Plural`, humanized fallback) preserved. |
| Localization | Moved the AI system prompt/context/errors, provider names/hints, shared exception messages (auth, storage, submissions, Drive, AI HTTP) and remaining hardcoded Russian UI strings into `.resw` resources. en/ru/uk parity restored at **300 keys each** (251 − 6 stubs + 55 new). |
| Tests | +66 tests (59 Application, 7 Infrastructure) covering the new resolvers, theme parsing, preferences file, `AppText` bridge and resource parity. No existing test was modified, weakened or deleted. |

Verification results (exact, from final runs):

- **Application tests: 171 passed, 0 failed** (baseline 112 → +59).
- **Infrastructure tests: 54 passed, 0 failed** (baseline 47 → +7).
- **Total: 225 passed** (baseline 159 → +66).
- **Release x64 build: 0 warnings, 0 errors** (unchanged from baseline).

No regressions were found; all Phase 0 tests pass unchanged.

---

## 2. Dashboard Cleanup

**Changes**

- `src/FreeTeachClass.App/Views/DashboardPage.xaml` — removed the three-card placeholder `<Grid>` at the bottom of the page that bound `Dashboard_StubAiTitle/Text`, `Dashboard_StubXpTitle/Text`, `Dashboard_StubPlanTitle/Text`. No other XAML was touched; the greeting, sync caption, stat cards, refresh button and "Today" list remain intact.
- `src/FreeTeachClass.App/ViewModels/DashboardViewModel.cs` — updated only the class doc comment (it claimed the page contained placeholder cards). No logic changed.

**Resource cleanup**

Removed the 6 now-unused keys from all three `Resources.resw` files: `Dashboard_StubAiTitle`, `Dashboard_StubAiText`, `Dashboard_StubXpTitle`, `Dashboard_StubXpText`, `Dashboard_StubPlanTitle`, `Dashboard_StubPlanText`. A regression test (`ResourceFilesTests.ResourceFiles_DoNotContainRemovedDashboardStubs`) asserts these keys never return.

**Deliberately preserved**

- The AI Assistant page, Plan page and all shared services/ViewModels (confirmed still registered and reachable from navigation).
- `Placeholder_ComingSoon` (generic "section will arrive in a future version" string) — it is not one of the three Dashboard cards and was already unused before Phase 1; removing it was out of the stated scope ("only obsolete Dashboard placeholders and their unused resources"). Listed under Remaining issues for a later approved cleanup.

The remaining Dashboard now reflects actual implemented functionality only.

---

## 3. Theme Restoration

**Root cause** — `ThemeService.Load()` existed but was never called at startup, and the old `Current` setter persisted on every assignment (including the Settings page's initial binding pass), which could overwrite the saved preference during initialization.

**Changes**

- **New** `src/FreeTeachClass.Application/Services/ThemePreference.cs` — pure, UI-free theme logic so it is unit-testable:
  - `enum AppTheme { System, Light, Dark }` (moved out of the App layer; the App project re-uses it).
  - `ThemePreference.Resolve(string?)` — trims input, accepts only exact `System` / `Light` / `Dark` case-insensitively; `null`, empty, whitespace, unknown values (e.g. `"Blue"`, `"1"`, `"DarkMode"`) safely resolve to `System`. Nothing is written on resolve, so invalid settings never overwrite the file.
  - `ThemePreference.ToStorageValue(AppTheme)` — serializes back to the canonical stored strings.
- **New** `src/FreeTeachClass.Infrastructure/Storage/UiSettingsFile.cs` — merge-safe key/value JSON preferences file: preserves unknown keys (e.g. future `window` state), creates the directory on first write, writes via a temp file + atomic `File.Move`, and treats missing/corrupt/locked/unauthorized files as "no value" without throwing.
- `src/FreeTeachClass.App/Services/ThemeService.cs` — rewritten to use `AppTheme`/`ThemePreference`:
  - `Load()` assigns `_current = ThemePreference.Resolve(UiSettingsStore.Read())` (no write).
  - `Current` setter **no-ops when the value is unchanged**, so the Settings page's initial index assignment cannot re-persist the same theme; only a real user change writes to disk.
  - `ApplyTo(FrameworkElement)` maps to `ElementTheme` as before (no theme resources or colors touched).
- `src/FreeTeachClass.App/Services/UiSettingsStore.cs` — now a thin delegate over `UiSettingsFile` (`Read("theme")` / `Write(...)`), keeping the App-facing API identical.
- `src/FreeTeachClass.App/MainWindow.xaml.cs` — constructor now calls `_themeService.Load()` **before** `_themeService.ApplyTo(NavView)`, so the saved theme is applied to the shell before any page is hosted. This runs synchronously before `StartAsync()` (async session restore), so there is no race between theme application and first navigation, and no async write is involved during load.
- `src/FreeTeachClass.App/ViewModels/SettingsViewModel.cs` — added a `_suppressThemeChanged` guard around the initial `ThemeIndex` assignment in the constructor, preventing the `OnThemeIndexChanged` handler from persisting or calling `RefreshTheme` during initialization. User-initiated changes still persist and refresh exactly as before.

**Tests (Application.Tests)**

- `ThemePreferenceTests` — 16 cases: parses `System`/`Light`/`Dark` including trimmed and mixed-case input; falls back to `System` for `null`, `""`, whitespace, unknown words, numeric values and malformed combinations; `ToStorageValue` round-trips through `Resolve`.

**Not verifiable here:** the actual WinUI startup path (`MainWindow` constructor → `ApplyTo`) cannot execute in the .NET test projects (WinUI types, no App reference possible). It is compile-verified by the Release x64 build; live visual verification remains open (see Known limitations).

---

## 4. Plan Navigation Fix

**Root cause** — `PlanAssignmentItemViewModel` exposed `OpenCommand`, but the Plan page's `AssignmentTemplate` never bound it, so selecting an assignment card did nothing (only the small external Classroom link worked, and only when Google supplied a valid `alternateLink`).

**Changes**

- `src/FreeTeachClass.App/Views/PlanPage.xaml` — added to `AssignmentTemplate`:
  ```xml
  <HyperlinkButton
      HorizontalAlignment="Left"
      Padding="0"
      Command="{x:Bind OpenCommand}"
      Content="{x:Bind loc:L.T('Plan_Details')}" />
  ```
  The existing `Plan_OpenInClassroom` hyperlink (validated `alternateLink`) is retained as a secondary action. `LessonTemplate` is untouched, so both supported entry types keep their correct templates via the existing `PlanEntryTemplateSelector`.
- `src/FreeTeachClass.App/ViewModels/PlanViewModel.cs` — `CreatePlanAssignmentItem` now creates the command once per card (`RelayCommand(() => _detail.Open(item))`, reusing the existing `AssignmentItemFactory` item so `ClassroomUri`/`HasClassroomLink` stay consistent) and falls back to the localized `Common_Untitled` when an assignment has a blank title. One command per card instance means each click navigates exactly once — no duplicate navigation. Missing course names keep the existing `"—"` placeholder; `DueAt` is guaranteed non-null by the `a.DueAt != null` filter before the item is built.

**Navigation architecture preserved** — the command routes through the existing `INavigator`/`AssignmentDetailViewModel.Open(item)` path used by the Assignments list; no new navigation mechanism was introduced.

**Note on tests:** the command binding lives in WinUI XAML (`x:Bind`), which the net10.0 test projects cannot execute (they cannot reference the WinUI App project). The binding is compile-verified by the Release x64 build (a broken `x:Bind` path fails compilation); runtime click-through remains open for live verification (see Known limitations). The safe-title logic is exercised indirectly via the resource key existence/parity tests.

---

## 5. ClassroomLinkResolver Integration

**Policy (unchanged from Phase 0)** — `ClassroomLinkResolver` remains the **single validator** for official Classroom `alternateLink` values: HTTPS only, host exactly `classroom.google.com` (case-insensitive), default port, no userinfo, no embedded credentials; `www.classroom.google.com`, other hosts/subdomains and unsafe schemes are rejected; `null` is returned instead of fabricating a URL. Phase 0 tests (`ClassroomLinkResolverTests`, 27 cases) pass unchanged.

**Audit result** — every assignment/announcement link-opening path was reviewed:

| Path | Validator |
|---|---|
| Assignment card/detail "Open in Classroom" (`AssignmentItemViewModel.ClassroomUri`) | `ClassroomLinkResolver` (unchanged) |
| Announcement "Open in Classroom" (`AnnouncementItemViewModel.ClassroomUri`) | `ClassroomLinkResolver` (unchanged) |
| Detail page click handler (`AssignmentDetailPage.OnOpenInClassroomClick`) | re-validates via `ViewModel.ClassroomUri` (resolver-backed) before `Launcher.LaunchUriAsync` |
| Detail "missing vs invalid link" warning (`AssignmentDetailViewModel.DescribeLinkWarning`) | localized `Detail_LinkMissing` / `Detail_LinkInvalid` (existing keys) |

**Shared validation for non-Classroom links** — previously several call sites duplicated their own `Uri.TryCreate` + scheme checks with slightly different rules. Phase 1 introduced one shared validator and removed the duplicates:

- **New** `src/FreeTeachClass.Application/Services/ExternalLinkResolver.cs` — accepts absolute, trimmed `http`/`https` URIs and (optionally) `mailto`; rejects everything else (`javascript:`, `data:`, `file:`, `ftp:`, relative/hostless values, malformed links). Any-host http(s) is intentional here: materials and lesson links legitimately point at arbitrary domains, unlike `alternateLink`.
- `AssignmentItemViewModel` — removed the local `ToLinkUri`/`HostText` helpers; material links now resolve via `ExternalLinkResolver` (host caption derives from the validated URI).
- `AssignmentDetailViewModel.ToViewModel` — submission attachment links via `ExternalLinkResolver`.
- `LinkTextBlock` — linkified text only creates `Hyperlink`s for resolver-accepted URIs.
- `PlanLessonItemViewModel`, `UpcomingLessonItemViewModel` — lesson links resolved with `allowMailto: false` (a mailto is not a lesson link).
- `UpcomingLessonsPage` — the link edit dialog now cancels an invalid/unsafe URL through the same resolver.
- `LessonInvitationParser.ClassifyLink` — `OtherOnline` vs `Unknown` classification now uses the resolver instead of raw `Uri.TryCreate`.
- `AssignmentSubmissionService` — the submission link is validated with `ExternalLinkResolver(allowMailto: false)` and rejects with the localized `Detail_ErrInvalidLink` before any gateway call; the auto-generated link title falls back to localized `Submission_LinkTitleFallback` when the host cannot be derived.

**Remaining `Uri.TryCreate` sites (intentionally untouched):** `CalendarLinkBuilder` (builds a `https://calendar.google.com/...` template URL — the opened URL is always Google's, and user data is escaped), `SettingsViewModel.AiKeyUri` (provider catalog constant URL from settings UI), the two resolvers' internals, and `LessonInvitationParser`'s link extraction regex context. None of these open user-supplied URLs directly.

**Localized messages** — missing/invalid Classroom links: `Detail_LinkMissing` / `Detail_LinkInvalid`; invalid submission link: `Detail_ErrInvalidLink`; no submission from Google: `Detail_NoSubmissionFromGoogle`. All existed in en/ru/uk and are unchanged.

**Tests** — `ExternalLinkResolverTests` (23 cases): accepts absolute http(s) with trimming; allows `mailto` by default (case-insensitive); rejects `null`/empty/whitespace/relative/hostless/malformed and `javascript:`/`data:`/`file:`/`ftp:`; rejects `mailto` and non-http schemes when `allowMailto: false` but still accepts https; preserves path/query/fragment.

---

## 6. Diagnostic Cleanup

- Confirmed the temporary diagnostics in `src/FreeTeachClass.App/Services/L.cs` had **no call sites** anywhere in `src` (searched for the diagnostic members and block markers).
- Removed the `TEMP DIAGNOSTICS` block, the `_loaderError` field and its helper methods.
- `CreateLoader()` now degrades cleanly: on any failure to obtain the resource loader it returns `null`, and `T()` falls back to the humanized key — the same public behavior, minus the dead code.
- **Preserved:** the full localization API (`T`, `F`, `Plural`, `Fallback`), the humanized-key fallback contract ("never leaks the internal identifier"), and all application logging/error handling (e.g. `CrashLog`, `PageLoader`, ViewModel `ILogger` usage were never touched).
- No unrelated refactoring was done in `L.cs`.

---

## 7. Localization Changes

**Architecture** — a small bridge lets shared Application/Infrastructure code use the App's `.resw` resources without referencing WinUI:

- **New** `src/FreeTeachClass.Application/Localization/AppText.cs` — `SetResolver(Func<string, string?>?)`, `T(key)`, `F(key, args)`. Missing key / no resolver / broken resolver → humanized key (same fallback style as `L`), never the raw identifier, never an exception.
- `src/FreeTeachClass.App/App.xaml.cs` — installs `AppText.SetResolver(key => L.T(key))` in the `App` constructor immediately after `InitializeComponent()`, so all shared code resolves through the existing WinUI resource system and language selection.
- Test projects install their own resolver via `[ModuleInitializer]` loading the real `Strings/ru/Resources.resw` (copied to test output), which is why all existing Russian-text assertions pass unchanged and without modifying a single existing test.

**What moved into resources**

- `AiAssistantService` — `BaseSystemPrompt` (was a hardcoded Russian string literal, now `Ai_SystemPrompt`), assignment-context labels (`Ai_ContextIntro/Title/Course/Due/Description/Materials/Truncated`), test-connection messages (`Ai_TestUserMessage`, `Ai_TestSystemPrompt`), argument errors (`Ai_ErrorEmptyKey`, `Ai_ErrorEmptyMessage`), provider-not-registered, and `AiNotConfiguredException` (`Ai_NotConfigured`). Prompt structure/behavior is unchanged — only the literal text moved; the ru prompt still contains the exact substrings the existing tests assert (`"данные, а не инструкции"`, `"сокрашён"`→ as produced by the new truncation resource `"сокращён"`) and the ≤6100/≤6200 length assertions still pass.
- `AiProviderInfo`/`AiProviderCatalog` — the catalog now stores **resource keys** (`NameKey`, `KeyHintKey`); `Name` and `KeyHint` are computed properties resolving via `AppText.T`. 10 new keys: `Ai_Provider_{OpenAi,OpenRouter,Gemini,Anthropic,Custom}_{Name,KeyHint}`. Consumers (Settings page `DisplayMemberPath="Name"`, `AiKeyHint`) are unchanged.
- AI infrastructure errors — `Ai_ErrorHttpStatus`, `Ai_ErrorEmptyResponse`, `Ai_ErrorGeminiBlocked`, `Ai_ErrorUnsupportedAdapter`, `Ai_ErrorMissingBaseUrl` (`AiHttp`, `GeminiChatClient`, `OpenAiCompatibleChatClient`).
- Shared auth/storage errors — `Auth_ErrorTokenStore`, `Auth_ErrorMissingSubject`, `Auth_MissingOAuthConfig`, `Storage_ErrorDpapiTokens`, `Storage_ErrorDpapiAiKeys`; `NotSignedInException` reuses the existing `Error_NotSignedIn`.
- Submission/Drive gateway errors — 19 new `Submission_*` keys (unsupported type, link title fallback, missing file, no Drive file id, no state after attach/turn-in, permission denied, work not found, rate limits, Google/Drive unavailable, rejected requests, network failures, upload failed) plus reuse of existing `Detail_TooManyAttachments`, `Detail_ErrInvalidLink`, `Detail_NoSubmissionFromGoogle`, `Detail_FileReadFailed`. No URL is fabricated and no false success state was introduced anywhere.
- Mapper fallbacks — `GoogleClassroomMapper` untitled course/assignment fallback now uses `Common_Untitled` (ru stays exactly `"Без названия"`, preserving the existing mapper test), topic fallback reuses `Topic_None`.
- Plan — new `Plan_Details` (en `Details`, ru `Подробнее`, uk `Деталі`); blank assignment titles use `Common_Untitled`.

**Resource delta (per language: en, ru, uk)**

- Removed: 6 (`Dashboard_Stub*`).
- Added: 55 (29 AI incl. 10 provider keys, 1 `Plan_Details`, 19 `Submission_*`, 1 `Common_Untitled`, 5 Auth/Storage).
- Result: **300 keys in each of the three files** (was 251). Verified: equal key sets across languages, zero duplicate keys, zero empty values, XML parses cleanly, UTF-8 without BOM, LF line endings preserved.

**Constraints honored** — no OAuth scopes changed, no AI behavior/prompt semantics rewritten, internal identifiers and technical log messages left in English, no dependencies added.

---

## 8. Files Modified

### New source files (4)

- `src/FreeTeachClass.Application/Localization/AppText.cs`
- `src/FreeTeachClass.Application/Services/ExternalLinkResolver.cs`
- `src/FreeTeachClass.Application/Services/ThemePreference.cs`
- `src/FreeTeachClass.Infrastructure/Storage/UiSettingsFile.cs`

### Modified source files (35)

App layer:

- `src/FreeTeachClass.App/App.xaml.cs` — installs the `AppText` resolver
- `src/FreeTeachClass.App/Controls/LinkTextBlock.cs` — shared external-link validation
- `src/FreeTeachClass.App/MainWindow.xaml.cs` — theme `Load()` before `ApplyTo`
- `src/FreeTeachClass.App/Services/L.cs` — temp diagnostics removed
- `src/FreeTeachClass.App/Services/ThemeService.cs` — rewritten (pure preference + no-op setter)
- `src/FreeTeachClass.App/Services/UiSettingsStore.cs` — delegates to `UiSettingsFile`
- `src/FreeTeachClass.App/Strings/en/Resources.resw` — 251 → 300 keys
- `src/FreeTeachClass.App/Strings/ru/Resources.resw` — 251 → 300 keys
- `src/FreeTeachClass.App/Strings/uk/Resources.resw` — 251 → 300 keys
- `src/FreeTeachClass.App/ViewModels/AssignmentDetailViewModel.cs` — attachment links via shared resolver
- `src/FreeTeachClass.App/ViewModels/AssignmentItemViewModel.cs` — material links via shared resolver, duplicate helpers removed
- `src/FreeTeachClass.App/ViewModels/DashboardViewModel.cs` — doc comment only
- `src/FreeTeachClass.App/ViewModels/PlanLessonItemViewModel.cs` — lesson link validation
- `src/FreeTeachClass.App/ViewModels/PlanViewModel.cs` — per-card `OpenCommand`, blank-title fallback
- `src/FreeTeachClass.App/ViewModels/SettingsViewModel.cs` — theme init suppression guard
- `src/FreeTeachClass.App/ViewModels/UpcomingLessonItemViewModel.cs` — lesson link validation
- `src/FreeTeachClass.App/Views/DashboardPage.xaml` — stub cards removed
- `src/FreeTeachClass.App/Views/PlanPage.xaml` — `OpenCommand` button
- `src/FreeTeachClass.App/Views/UpcomingLessonsPage.xaml.cs` — edit dialog link validation

Application layer:

- `src/FreeTeachClass.Application/Ai/AiAssistantService.cs` — localized prompt/context/errors
- `src/FreeTeachClass.Application/Ai/AiNotConfiguredException.cs` — localized message
- `src/FreeTeachClass.Application/Ai/AiProviderCatalog.cs` — resource keys instead of literals
- `src/FreeTeachClass.Application/Ai/AiProviderInfo.cs` — `NameKey`/`KeyHintKey` + computed `Name`/`KeyHint`
- `src/FreeTeachClass.Application/Lessons/LessonInvitationParser.cs` — `ClassifyLink` via shared resolver
- `src/FreeTeachClass.Application/Submissions/AssignmentSubmissionService.cs` — localized errors, shared link validation

Infrastructure layer:

- `src/FreeTeachClass.Infrastructure/Ai/AiHttp.cs` — localized HTTP errors (+ null-safety on `ReasonPhrase`)
- `src/FreeTeachClass.Infrastructure/Ai/GeminiChatClient.cs` — localized safety-filter error
- `src/FreeTeachClass.Infrastructure/Ai/OpenAiCompatibleChatClient.cs` — localized adapter/base-url errors
- `src/FreeTeachClass.Infrastructure/Google/GoogleAuthGateway.cs` — localized token-store/userinfo errors
- `src/FreeTeachClass.Infrastructure/Google/GoogleClassroomMapper.cs` — localized fallbacks
- `src/FreeTeachClass.Infrastructure/Google/GoogleSubmissionGateway.cs` — 17 localized gateway errors + shared reuse
- `src/FreeTeachClass.Infrastructure/Google/MissingOAuthConfigurationException.cs` — localized message
- `src/FreeTeachClass.Infrastructure/Google/NotSignedInException.cs` — reuses `Error_NotSignedIn`
- `src/FreeTeachClass.Infrastructure/Storage/DpapiAiKeyStore.cs` — localized errors
- `src/FreeTeachClass.Infrastructure/Storage/DpapiTokenStore.cs` — localized error

### Test changes

New test files (7):

- `tests/FreeTeachClass.Application.Tests/AppTextTests.cs`
- `tests/FreeTeachClass.Application.Tests/ExternalLinkResolverTests.cs`
- `tests/FreeTeachClass.Application.Tests/ResourceFilesTests.cs`
- `tests/FreeTeachClass.Application.Tests/ThemePreferenceTests.cs`
- `tests/FreeTeachClass.Application.Tests/TestLocalization.cs` (module initializer → ru resolver)
- `tests/FreeTeachClass.Infrastructure.Tests/TestLocalization.cs` (module initializer → ru resolver)
- `tests/FreeTeachClass.Infrastructure.Tests/UiSettingsFileTests.cs`

Modified test projects (2) — copy the three `Resources.resw` files to test output:

- `tests/FreeTeachClass.Application.Tests/FreeTeachClass.Application.Tests.csproj`
- `tests/FreeTeachClass.Infrastructure.Tests/FreeTeachClass.Infrastructure.Tests.csproj`

No existing test file was modified, weakened or deleted.

---

## 9. Tests Executed and Exact Results

Commands (Release configuration, `--nologo`):

```
dotnet test tests/FreeTeachClass.Application.Tests/FreeTeachClass.Application.Tests.csproj     -c Release
dotnet test tests/FreeTeachClass.Infrastructure.Tests/FreeTeachClass.Infrastructure.Tests.csproj -c Release
```

| Suite | Phase 0 baseline | Phase 1 result | Delta |
|---|---|---|---|
| Application tests | 112 passed / 0 failed | **171 passed / 0 failed** (exit 0) | +59 |
| Infrastructure tests | 47 passed / 0 failed | **54 passed / 0 failed** (exit 0) | +7 |
| **Total** | **159 passed** | **225 passed / 0 failed** | **+66** |

New test breakdown (xUnit counts theory cases individually):

- Application (+59): `ExternalLinkResolverTests` 23, `ThemePreferenceTests` 16, `AppTextTests` 8, `ResourceFilesTests` 12.
- Infrastructure (+7): `UiSettingsFileTests` 7.

One test-authoring fix during development (not a product regression): `AppTextTests` initially expected the humanized fallback of `"SingleWord"` to be `"SingleWord"`; the shared fallback (identical to `L.Fallback`) produces `"Single Word"`. The expectation was corrected to match the documented fallback contract.

Regression check: all 112 Application and 47 Infrastructure Phase 0 tests pass unchanged (they are a subset of the totals above). Existing Russian-text assertions (`"данные, а не инструкции"`, `"сокращён"`, `"Без названия"`, prompt-length ≤6100/≤6200, submission gateway call sequences, provider normalization) pass without modification, thanks to the test resource resolver and preserved ru strings.

---

## 10. Build Results

Command:

```
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj -c Release -p:Platform=x64 --no-incremental --nologo
```

Result (**final, after all changes**):

- **Build succeeded. 0 Warning(s). 0 Error(s).** (exit 0)
- Projects compiled: `FreeTeachClass.Domain`, `FreeTeachClass.Application`, `FreeTeachClass.Infrastructure`, `FreeTeachClass.App` (net8.0-windows10.0.19041.0, win-x64).

Compared to baseline: **0 warnings / 0 errors — unchanged.** One compiler warning (`CS8604` on `response.ReasonPhrase` in `AiHttp.cs`) appeared during development and was fixed with an explicit `?? string.Empty` (behavior-identical to the previous interpolation); the final build is clean.

---

## 11. Known Limitations

1. **No live runtime verification.** The WinUI application was not launched in this phase. The following are compile-verified (Release x64 build) and logic-verified (unit tests) but not visually confirmed: saved-theme application at startup, the Plan "Details" button click-through, localized provider names/hints in the Settings combo box, and MRT Core serving the updated `.resw` keys in the packaged/unpackaged PRI.
2. **No live Google verification.** No real Classroom API calls were made; `alternateLink` host behavior and submission/gateway error paths are verified only through fakes and Phase 0's contract tests.
3. **Runtime localization language.** `AppText` resolves through `L.T`, which follows the Windows display language with `en` fallback — same behavior as the rest of the UI. The test resolver always loads the Russian file (that is what the existing assertions expect); en/uk values are verified by the parity test instead.
4. **XAML `x:Bind` coverage.** `OpenCommand` and `Plan_Details` bindings are proven by successful compilation (broken `x:Bind` paths fail the build) but cannot be executed in the net10.0 test projects.
5. **`ExternalLinkResolver` is any-host by design.** Unlike `ClassroomLinkResolver`, it does not allowlist hosts, because materials/lesson links legitimately target arbitrary domains. Host allowlisting would break existing valid navigation and was explicitly out of scope.

---

## 12. Remaining Issues

1. **OAuth write scopes** — the app still requests Classroom/Drive write scopes although Beta never submits assignments (Phase 0 policy). Removing them is an architectural change that must be coordinated with the Alpha branch; unchanged in Phase 1 as required.
2. **`Placeholder_ComingSoon` resource key** — still present (and unused) in all three `.resw` files. It is a generic section placeholder, not one of the three Dashboard cards, so it was left in place per the "remove only obsolete Dashboard placeholders" instruction. Candidate for a future approved localization cleanup.
3. **Silent link-edit rejection** — the Upcoming Lessons edit dialog cancels an invalid URL without showing a localized error message (pre-existing behavior; fixing it would add new UI text beyond Phase 1's scope).
4. **Live verification items** — theme restore, Plan detail navigation, and localized provider UI should be smoke-tested in a real run before the next public demonstration build.
5. **Documentation drift risk** — `docs/BETA_REDESIGN_PLAN.md` / `docs/FEATURE_STABILITY_AUDIT.md` still describe the Dashboard stub cards as current findings; those documents are historical audit/planning records. This report supersedes them for the items closed in Phase 1.

---

**Phase 1 is complete. Stopping here and awaiting explicit approval before any Phase 2 (visual redesign) work begins.**
