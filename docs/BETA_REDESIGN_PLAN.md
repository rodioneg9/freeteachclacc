# FreeTeachClass Beta — Redesign Plan & Repository Reconnaissance

**Date:** 2026-12-16  
**Mission:** Beta Branch Reconnaissance and Redesign Planning  
**Active product:** FreeTeachClass (`beta`)  
**Status:** Plan for review — **no implementation started**  
**Repository change in this mission:** creation of this document only

> **Evidence legend used throughout this document**
>
> - **[Verified]** — directly observed in the repository or from executed commands/builds in this environment.
> - **[Assumption]** — reasonable inference where the repository cannot prove the claim (notably branch history, which is unavailable here).
> - **[Recommendation]** — proposed decision for approval; not yet implemented.

---

## 1. Current Repository and Branch Status

### 1.1 Git / Branch Verification

| Check | Result | Evidence |
|---|---|---|
| Current branch is `beta` | **Could not be verified** | `git status`, `git branch -a`, and `git log` all fail with `fatal: not a git repository (or any of the parent directories): .git`. |
| Repository `.git` metadata | **Missing** | No `.git` directory in `D:\classroo-asistnt-final-beta` or its parent. **[Verified]** |
| `alpha` branch untouched / compatibility | **Cannot be compared** | No Git history or worktree is present in the working directory. **[Verified]** |
| AGENTS.md branch declaration | Declares product manifest for `beta` | `AGENTS.md` lines 1–13. **[Verified]** |

**Consequence:** This mission could not confirm the active branch, could not inspect `alpha`, and could not inspect branch differences. All source inspection happened against the filesystem snapshot in `D:\classroo-asistnt-final-beta`, which is assumed to represent the intended `beta` snapshot because it contains the Beta manifest and Beta-oriented feature state. No branch switching, commit, push, or merge was performed.

> **[Recommendation]** Restore or provide Git metadata (or a proper `beta` checkout) before implementation begins so changes can be reviewed, diffed, and rolled back. Until then, treat the working directory as the single source of truth.

### 1.2 Solution Structure

**[Verified]** `FreeTeachClass.slnx` defines six projects under `src/` and `tests/`:

| Project | Path | Target Framework | Type |
|---|---|---|---|
| `FreeTeachClass.Domain` | `src/FreeTeachClass.Domain` | `net8.0` | Class library |
| `FreeTeachClass.Application` | `src/FreeTeachClass.Application` | `net8.0` | Class library |
| `FreeTeachClass.Infrastructure` | `src/FreeTeachClass.Infrastructure` | `net8.0` | Class library |
| `FreeTeachClass.App` | `src/FreeTeachClass.App` | `net8.0-windows10.0.19041.0` | WinExe (WinUI 3) |
| `FreeTeachClass.Application.Tests` | `tests/FreeTeachClass.Application.Tests` | `net10.0` | xUnit test project |
| `FreeTeachClass.Infrastructure.Tests` | `tests/FreeTeachClass.Infrastructure.Tests` | `net10.0` | xUnit test project |

### 1.3 Toolchain and Dependency Versions

**[Verified]**

- Installed .NET SDK: **10.0.400** (only SDK reported by `dotnet --list-sdks`).
- Installed runtimes include `Microsoft.NETCore.App 10.0.11` and `5.0.17`; no .NET 8 runtime is listed, yet the `net8.0` libraries and the `net8.0-windows` App project built successfully.
- `dotnet workload list` reports **no installed workloads**; the WinUI App nevertheless restored and built using NuGet packages.
- `Directory.Build.props`: `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<LangVersion>latest</LangVersion>`, CS1591 suppressed.

Dependencies (`*.csproj`):

| Package | Version | Used by |
|---|---|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | App |
| `Microsoft.Extensions.DependencyInjection` | 10.0.13 | App |
| `Microsoft.Extensions.Logging` | 10.0.13 | App |
| `Microsoft.Windows.SDK.BuildTools` | 10.0.28000.2705 | App |
| `Microsoft.WindowsAppSDK` | 2.5.1 | App |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.13 | Application |
| `Microsoft.Extensions.Logging.Abstractions` | 10.0.13 | Application |
| `Google.Apis.Auth` | 1.77.0 | Infrastructure |
| `Google.Apis.Classroom.v1` | 1.76.0.4254 | Infrastructure |
| `Google.Apis.Drive.v3` | 1.77.0.4301 | Infrastructure |
| `System.Security.Cryptography.ProtectedData` | 10.0.13 | Infrastructure |
| `Microsoft.NET.Test.Sdk` | 18.11.0 | Test projects |
| `xunit` | 2.9.3 | Test projects |
| `xunit.runner.visualstudio` | 4.0.1 | Test projects |

App project properties (`src/FreeTeachClass.App/FreeTeachClass.App.csproj`):

- `WindowsPackageType=MSIX`, `WindowsAppSDKSelfContained=true`, `SelfContained=true`, `Platforms=x64`, `RuntimeIdentifiers=win-x64`, `TargetPlatformMinVersion=10.0.17763.0`.
- Packaging metadata still says **Classroom Assistant** (`PackageId=ClassroomAssistant`, `PackageName`/`AppDisplayName`/`AppDescription`), while `MainWindow.xaml` title and `WelcomePage.xaml` heading say **FreeTeachClass**.
- `Package.appxmanifest` identity: `Name="ClassroomAssistant"`, `Publisher="CN=ClassroomAssistant"`, `Version="1.0.0.1"` (csproj `PackageVersion` is `1.0.0.0` and assembly/package version is `1.0.0.0` — mismatch). Assets are 67-byte 1×1 transparent placeholders (`docs/MSIX_VALIDATION.md`).

### 1.4 Build and Test Results in This Environment

All commands below were executed during this mission; exact outputs are summarized.

| Command | Result |
|---|---|
| `dotnet test tests/FreeTeachClass.Application.Tests/FreeTeachClass.Application.Tests.csproj --verbosity minimal` | **Passed — 81 passed, 0 failed, 0 skipped** (651 ms) |
| `dotnet test tests/FreeTeachClass.Infrastructure.Tests/FreeTeachClass.Infrastructure.Tests.csproj --verbosity minimal` | **Passed — 43 passed, 0 failed, 0 skipped** (~2 s) |
| `dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj --configuration Release --verbosity minimal` | **Build succeeded — 0 warnings, 0 errors** (all four `src` projects built) |
| **Total tests** | **124 passed / 124, 0 failed** |

**Not executed in this mission:** full solution build (`dotnet build FreeTeachClass.slnx`), Release test runs, MSIX generation/publish (`dotnet publish ... -p:EnableMsixTooling=true -p:PublishAppxPackage=true`), and live application UI/OAuth testing (would require Google credentials and interactive browser). Builds produced `bin/`/`obj/` outputs only; no source or project file was modified.

### 1.5 Existing Documentation and Its Accuracy

Present in `docs/`:

- `PROJECT_AUDIT.md` (dated 2026-12-06)
- `AUDIT_VALIDATION.md` (2026-12-06)
- `CI_SETUP.md` (2026-12-06)
- `MSIX_PACKAGING.md` (2026-12-06)
- `MSIX_VALIDATION.md` (2026-12-06)
- `PLACEHOLDER_CLEANUP_PLAN.md` (2026-12-06, includes completion notes)
- `PLAN_PAGE_ENHANCEMENT_PLAN.md` (2026-12-07, plan only at the time; current code already contains the merged Plan implementation)

**[Verified] Stale or inaccurate claims in those documents compared with current source:**

| Earlier claim | Current reality |
|---|---|
| "No CI/CD pipeline" (`PROJECT_AUDIT.md`, `AUDIT_VALIDATION.md`) | `.github/workflows/ci.yml` exists. |
| "No MSIX packaging" (`AUDIT_VALIDATION.md`) | `WindowsPackageType=MSIX`, `Package.appxmanifest`, and `Assets/` exist. |
| `AchievementsPage` placeholder registered in DI/navigation | No `PlaceholderPages.cs`, no `AchievementsPage`, no `Achievements` in `AppServices.cs`, `MainWindow.xaml`, or `PageKey.cs`. |
| `PlanPage` is a placeholder / only confirmed lessons | `PlanViewModel` already merges confirmed lessons and published assignments with due dates using `PlanEntryTemplateSelector`. |
| `App` could not be built without workload / failed on disk space | App project built successfully in this environment with 0 warnings/errors. |
| "13 ViewModels / 13 XAML pages" (audit summary) vs "10 pages" | Actual: **10 pages** and **10 registered ViewModels** (plus helper item view models). |
| CI runs on branch pushes? | Workflow triggers only on `main` and `develop`, not `beta`. |

The documents remain useful historical records, but the Beta redesign plan below is based on direct source inspection, not those reports.

---

## 2. Existing Architecture

**[Verified]** Clean four-layer dependency structure:

```
FreeTeachClass.Domain          (net8.0, no project references)
        ↑
FreeTeachClass.Application     (net8.0, references Domain)
        ↑
FreeTeachClass.Infrastructure  (net8.0, references Application + Domain)
        ↑
FreeTeachClass.App             (WinUI 3, references Application + Infrastructure)
```

Test projects reference Application and Infrastructure respectively; there is **no App/UI test project**.

### 2.1 Domain Layer (`src/FreeTeachClass.Domain`)

- Ports: `IClassroomDataSource`, `ILocalDataStore`, `ISecureTokenStore`.
- Entities (records): `Course`, `Assignment`, `Announcement`, `CourseMaterial`, `CourseTopic`, `AssignmentSubmission`, `StudentSubmissionSummary`, `SubmissionAttachment`, `UpcomingLesson`, `UserProfile`.
- Enums: `AiProviderKind`, `AssignmentSource`, `AssignmentState`, `AssignmentWorkType`, `CourseMaterialKind`, `CourseState`, `LessonKind`, `LessonStatus`, `SubmissionState`.

### 2.2 Application Layer (`src/FreeTeachClass.Application`)

- Services: `AuthenticationService` (`IAuthenticationService`), `ClassroomSyncService` (`IClassroomSyncService`), `DashboardService` (`IDashboardService`), `AssignmentFilterService`.
- Submissions: `AssignmentSubmissionService` (`IAssignmentSubmissionService`), `SubmissionException`, `SubmissionFile`, `SubmissionOutcome`. **Currently still includes the direct API write path (`SubmitAsync` → add link/file → `TurnInAsync`).**
- AI: `AiAssistantService` (`IAiAssistantService`), provider catalog (OpenAI, OpenRouter, Gemini, Anthropic, Custom OpenAI-compatible), DTOs, settings/key abstractions.
- Lessons: `LessonInvitationParser` (regex parsing of announcement text for dates/times/meeting links) and `UpcomingLessonMerger` (deduplication by `AnnouncementId`, preserves confirmed/dismissed state).
- Abstractions: `IGoogleAuthGateway`, `ISubmissionGateway`.
- DI registration: `ApplicationServiceCollectionExtensions.AddFreeTeachClassApplication()` registers authentication, sync, dashboard, AI assistant, and assignment submission services.

### 2.3 Infrastructure Layer (`src/FreeTeachClass.Infrastructure`)

- Google:
  - `GoogleAuthGateway`: OAuth 2.0 Authorization Code + PKCE via `GoogleWebAuthorizationBroker` (system browser, loopback redirect), silent restore, best-effort token revocation, OpenID Connect userinfo profile. Implements `IGoogleAuthGateway` and `IGoogleCredentialProvider`. **Requests `GoogleOAuthScopes.All` (9 scopes), including write scopes `classroom.coursework.me` and `drive.file`; `GoogleOAuthScopes.CurrentVersion = 3`.**
  - `GoogleClassroomDataSource`: courses.list (ACTIVE), courseWork.list (PUBLISHED per course), announcements.list (PUBLISHED), topics.list, bulk studentSubmissions.list (`courseId="-"`, `courseWorkId="-"`, `userId="me"`), best-effort author name resolution via userProfiles.get. Maps DTOs through `GoogleClassroomMapper` (due dates interpreted in local machine zone; date-only due dates become 23:59:59 local).
  - `GoogleSubmissionGateway`: read submission via `studentSubmissions.list`; write operations `modifyAttachments` and `turnIn` plus Drive upload (`drive.files.create`). Maps 401/403 to `SubmissionFailureKind.PermissionDenied`; code comments document Google's `ProjectPermissionDenied` restriction for coursework created outside the Cloud project.
  - `GoogleOAuthOptions`: credential resolution priority environment variables → `%LOCALAPPDATA%\FreeTeachClass\oauth-client.json` → built-in defaults; placeholder values rejected.
- Storage:
  - Root: `%LOCALAPPDATA%\FreeTeachClass` (`AppDirectories`): `cache/`, `logs/`, `tokens.dat`, `ui-settings.json`, `ai-settings.json`, `ai-keys.dat`, `auth-state.json`.
  - `DpapiTokenStore` (also implements Google `IDataStore`), `DpapiAiKeyStore` (DPAPI-protected per-user blobs), `JsonLocalDataStore` (thread-safe JSON cache with `SemaphoreSlim`; corrupted files treated as empty), `JsonAiSettingsStore`, `AuthStateStore` (scope version tracking).
- AI HTTP clients: `OpenAiCompatibleChatClient` (used for OpenAI, OpenRouter, Custom), `GeminiChatClient`, `AnthropicChatClient`.

### 2.4 App / Composition (`src/FreeTeachClass.App`)

- `App.xaml.cs`: attaches `CrashLog`, handles unhandled XAML exceptions by logging (and marking handled), launches `MainWindow` and calls `StartAsync()`.
- `AppServices.cs`: singleton composition root; registers logging (file logger under `logs/`), Application + Infrastructure services, `ThemeService`, `MainWindow`/`INavigator`, 10 ViewModels, 10 Pages.
- `MainWindow`: WinUI 3 `Window` with `NavigationView` (left pane, 230 px) + `RootGrid`; navigation swaps singleton page instances; startup silently restores session when token exists, else shows Welcome.
- `PageLoader`: hooks page `Loaded`/`Unloaded` to start/cancel ViewModel `LoadAsync` (pages are cached singletons).
- Shared app services: `L` localization (en/ru/uk `.resw`, 245 keys each, fallback humanized key), `ErrorMessages` mapping exceptions to localized text, `DateText` relative date formatting, `CalendarLinkBuilder` Google Calendar template links, `LinkTextParser`, `PageKey` enum, `ThemeService`, `UiSettingsStore`.

### 2.5 Sync / Data Flow

```
Google Classroom API
   → IClassroomDataSource (Infrastructure)
   → ClassroomSyncService (Application)
       courses → per-course coursework/topics/announcements (partial failures tolerated)
       → bulk submission states
       → announcement author names (best effort)
       → lesson detection + merge
   → ILocalDataStore (JSON cache)
   → ViewModels read cache only; Refresh commands call sync then reload
```

- AI requests go from `AssistantViewModel` → `IAiAssistantService` → selected `IAiChatClient` with optional assignment context built from the currently opened assignment. Keys are DPAPI-protected; chat history is in memory only.

---

## 3. Current UI Structure

**[Verified]**

### 3.1 Shell and Navigation

- `MainWindow.xaml`: title `FreeTeachClass`; `NavigationView` with `OpenPaneLength=230`, `IsBackButtonVisible=Collapsed`, `IsSettingsVisible=False`, `PaneDisplayMode=Left`; no responsive thresholds configured.
- Menu items (localized from `Nav_<Tag>` resource keys): **Dashboard, Courses, Assignments, Announcements, UpcomingLessons, Plan, Assistant**.
- Footer item: **Settings**.
- `WelcomePage` is not in the sidebar; shown when no restored session exists.
- Detail page `AssignmentDetail` is not in the sidebar; reached from list/dashboard/plan.
- No breadcrumbs, no back navigation button in the shell, no search box, no sync status indicator, no account profile/avatar in the shell, no window/custom title bar integration.

### 3.2 Theme and Styling

`App.xaml` contains:

- `XamlControlsResources` + three converters (`NullOrEmptyToVisibility`, `BooleanToVisibility`, `InverseBooleanToVisibility`).
- `ThemeDictionaries` Light/Dark defining 5 brushes only: `CardBackgroundBrush`, `CardBorderBrush`, `SubtleTextBrush`, `WarningTextBrush`, `SuccessTextBrush`.
  - Light: card `#F6F6F9`, border `#E3E3E8`, subtle text `#6E6E76`, warning `#B3261E`, success `#107C10`.
  - Dark: card `#2A2A2F`, border `#3B3B42`, subtle text `#9C9CA3`, warning `#F1707A`, success `#6CCB5F`.
- Styles: `CardStyle` (Border: themed background, 1px border, radius 12, padding 16), `PageTitleStyle` (based on `TitleTextBlockStyle`), `SectionTitleStyle` (based on `SubtitleTextBlockStyle`), `StatValueStyle` (28 px), `CaptionSecondaryStyle` (12 px, subtle brush), `BodyWrapStyle`.

### 3.3 Page-by-Page Summary

All pages use `ScrollViewer` → `StackPanel` with `MaxWidth` (1100 for content pages, 700 for Settings, 520 for Welcome), fixed `Padding="24,20,24,24"` and `Spacing="16"` (some vary), and `ItemsControl` with inline `DataTemplate`s. Compiled bindings (`x:Bind`) are used throughout. No `ListView`/`GridView` virtualization, no shared page header component, no skeletons.

| Page | Shell entry | Current content / behavior |
|---|---|---|
| `WelcomePage` | No (outside shell) | Centered "FreeTeachClass" title, tagline, Connect button, progress ring, error text, configuration hint. |
| `DashboardPage` | Yes (selected by default) | Greeting (user name), last sync text, Refresh button, status text; 3 stat cards (courses, active assignments, nearest deadline); "Today" list with assignment cards (link title + Details command); **3 static "Coming soon" cards** (AI assistant, XP/achievements, Planner) that do not navigate. |
| `CoursesPage` | Yes | Refresh button; cards per course with name, subtitle (section · room), assignment count; **not clickable / no course detail view**. |
| `AssignmentsPage` | Yes | Refresh; 2×2 filter grid: course, topic (depends on course + includes "no topic"), status (All/New/Not submitted/Submitted/Overdue), sort (due asc/desc, published desc/asc); status/empty text; list cards with linked title, course, topic, description preview, materials summary, badge, due text, Details command. |
| `AssignmentDetailPage` | No (from list/dashboard/plan) | Back to Assignments; title via `LinkTextBlock`; course/due/work type/max points; **Submission card** with status, existing attachments, file picker (up to 20 files), optional link text box, Submit button + confirmation dialog, warning `InfoBar`, "Open assignment in Classroom" hyperlink (`ClassroomUri` from `AlternateLink`) when web fallback is shown, "Ask AI" button; Description card; Materials card. **Currently wired to direct API submission.** |
| `AnnouncementsPage` | Yes | Refresh; course filter ComboBox; status/empty text; announcement cards with course, published text, author, linkified text, materials list, and "Open in Classroom" hyperlink. |
| `UpcomingLessonsPage` | Yes | Refresh; cards for detected lessons (drafts/confirmed, dismissed hidden) with subject, status badge, start time, course, kind, ambiguity/year warnings, meeting link, and Confirm/Edit/Dismiss actions; Edit `ContentDialog` with subject/date/time/URL validation. |
| `PlanPage` | Yes | Chronological merged list of confirmed lessons and published assignments with due dates (via `PlanEntryTemplateSelector`); lesson entries show link + Google Calendar link; assignment entries show due text (with overdue prefix) and "Open in Classroom" hyperlink. |
| `AssistantPage` | Yes | Provider/model subtitle, "Setup" button, no-key warning `InfoBar`, chat message list (newest bottom auto-scroll), empty state, attached assignment context banner with Clear, quick prompts (Explain / Plan / Check), Clear chat, input text box, Send/Cancel buttons, progress ring, status text, footer privacy note. |
| `SettingsPage` | Yes (footer) | Account card (name/email); Appearance card (theme System/Light/Dark ComboBox); AI card (provider ComboBox, editable model ComboBox, custom Base URL text box, API key `PasswordBox`, key hint, Get-key hyperlink, Save settings, Save key, Test, Delete key, busy ring, key status, AI status); Data card (last sync, Refresh data, Sign out, busy ring, status); About card. |

### 3.4 ViewModel Inventory

**[Verified]** 10 primary ViewModels: `WelcomeViewModel`, `DashboardViewModel`, `CoursesViewModel`, `AssignmentsViewModel`, `AssignmentDetailViewModel`, `AnnouncementsViewModel`, `UpcomingLessonsViewModel`, `PlanViewModel`, `AssistantViewModel`, `SettingsViewModel`. Helper item/view models: `AssignmentItemViewModel` + `AssignmentMaterialViewModel` + `AssignmentItemFactory`, `AnnouncementItemViewModel` (+ material view model), `UpcomingLessonItemViewModel`, `PlanLessonItemViewModel`, `PlanAssignmentItemViewModel`, `PlanEntryTemplateSelector`, `SubmissionFileViewModel`, `AiMessageViewModel`, `TodayEntryViewModel`, filter item classes.

All primary ViewModels live in the **App project** (`src/FreeTeachClass.App/ViewModels`) and are singletons registered in `AppServices.cs`. They use `CommunityToolkit.Mvvm` source generators (`[ObservableProperty]`, `[RelayCommand]`) and receive services via constructor injection.

---

## 4. Feature Inventory

**[Verified]** unless marked otherwise.

| Area | Feature | Status | Notes / Preservation requirement |
|---|---|---|---|
| Auth | OAuth 2.0 Authorization Code + PKCE, system browser + loopback | Implemented | Preserve. Currently requests write scopes too (see §6). |
| Auth | DPAPI token storage, silent session restore, scope version check | Implemented | Preserve. `GoogleOAuthScopes.CurrentVersion = 3`. |
| Auth | Sign-out with best-effort token revocation + local cache clear | Implemented | Preserve. |
| Auth | Profile from OpenID Connect userinfo | Implemented | Preserve. |
| Auth | OAuth client config priority env → `oauth-client.json` → defaults | Implemented | Preserve; no secrets in source. |
| Classroom read | Courses (ACTIVE, paginated) | Implemented | Preserve via sync service + cache. |
| Classroom read | Assignments/coursework (PUBLISHED, per course) | Implemented | Preserve. |
| Classroom read | Announcements (PUBLISHED) + author names | Implemented | Preserve. |
| Classroom read | Topics | Implemented | Preserve. |
| Classroom read | Bulk student submission states (`me`) | Implemented | Powers status filters and submission display. |
| Classroom read | Materials mapping (Drive/Link/YouTube/Form) | Implemented | Preserve. |
| Classroom read | Single submission detail for AssignmentDetail (status, attachments, grade, late flag) | Implemented | Read-only call through `IAssignmentSubmissionService.GetAsync` → `GoogleSubmissionGateway.GetStudentSubmissionAsync`. Keep for Beta status viewing. |
| Sync/cache | Incremental sync with partial-course failure tolerance, JSON cache, last-sync timestamp | Implemented | Preserve. Dashboard auto-syncs when stale > 10 min or on Refresh. |
| Submission write | Direct API submit (`modifyAttachments`, Drive upload, `turnIn`) | **Implemented in code — conflicts with Beta policy** | **Must not be invoked in Beta UI.** Shared Application/Infrastructure code and tests must be preserved for Alpha/shared use. |
| Submission write | Web fallback deep link via `AlternateLink` | Implemented as fallback after API failure | Must become the **primary/only** submission path in Beta. |
| Lessons | Invitation parsing from announcements (date/time/link), dedup/merge, draft/confirmed/dismissed, manual edit | Implemented | Preserve. |
| Dashboard | Counts, nearest deadline, today's list, last sync, manual refresh, auto-refresh | Implemented | Preserve behavior; remove placeholder cards. |
| Filtering | Course × topic × status × sort filters | Implemented | Preserve. |
| Plan | Confirmed lessons + published assignments with due dates, chronological merge | Implemented | Assignment entry exposes `OpenCommand` but XAML only shows external hyperlink (see §6). |
| AI | 5 catalog entries: OpenAI, OpenRouter, Gemini, Anthropic, Custom OpenAI-compatible; 5 registered clients | Implemented | Provider catalog counts separately from clients. Non-streaming chat; in-memory history. |
| AI | DPAPI key storage, JSON settings, provider/model/base-URL config, connection test | Implemented | Preserve. |
| AI | Contextual assistant with opened assignment context, quick prompts | Implemented | Preserve. |
| AI | Streaming, conversation persistence, external AI agents / MCP | Not implemented | P2 future; do not claim otherwise. |
| Settings | Account info, theme selection, AI settings/key management, refresh data, sign out, about | Implemented | Theme persistence currently not reloaded at startup (see §6). |
| Localization | en / ru / uk resources, 245 keys each, complete parity | Implemented | All three files have identical key sets. Language follows Windows display language; no runtime switch. |
| Theme | System / Light / Dark via `ThemeService` + persisted UI settings | Implemented | `ThemeService.Load()` exists but is never called (see §6). |
| Error UX | Exception → localized `ErrorMessages`; crash file logging | Implemented | No user-facing toast/notification system; status text/InfoBar only. |
| Startup | Silent restore or Welcome; unhandled exception logging | Implemented | Preserve. |
| CI | GitHub Actions workflow build + tests on Windows, artifact upload | Configured | Triggers only `main`/`develop`, not `beta`; workload install step unverified (see §6). |
| Packaging | MSIX config, manifest, placeholder assets | Configured (unsigned placeholders) | Assets are 1×1 PNGs; branding/version mismatches. |
| Tests | 124 unit tests (81 Application + 43 Infrastructure) | Passing | No UI tests, no ViewModel tests, no live Google integration tests. |

### 4.1 Placeholder / Non-functional UI Audit

- **[Verified] Stale placeholder cards:** `DashboardPage.xaml` ends with three static cards labeled via `Dashboard_StubAiTitle/Text` ("AI assistant … Coming soon."), `Dashboard_StubXpTitle/Text`, and `Dashboard_StubPlanTitle/Text` ("Planner … Coming soon."). Meanwhile the real Assistant and Plan pages already exist. These cards have no commands/links. They contradict actual functionality and should be removed or replaced by real navigation/real content during redesign.
- **[Verified] No page-level placeholder views remain:** `AchievementsPage` and `PlaceholderPages.cs` are absent; no references remain.
- **[Verified] Unused placeholder-style resource:** `Placeholder_ComingSoon` exists in all three `.resw` files; `Dashboard_Stub*` keys are only used by the stale dashboard cards.
- **[Verified] Dead diagnostic scaffolding:** `L.cs` contains blocks marked `TEMP DIAGNOSTICS (remove after verification)` (`BeginDiagnostics`, `AppendUiDump`, fallback logging to `%TEMP%\ftc-l10n-diag.txt`) that are not called by app code.
- **[Verified] AI features not implemented:** streaming and persisted conversations are not present; the Assistant says nothing about future features in code except its existing UI.

---

## 5. Existing Reusable Components

**[Verified] Current reusable pieces:**

| Type | Location | Notes |
|---|---|---|
| Global styles/brushes | `src/FreeTeachClass.App/App.xaml` | `CardStyle`, `PageTitleStyle`, `SectionTitleStyle`, `StatValueStyle`, `CaptionSecondaryStyle`, `BodyWrapStyle`; Light/Dark theme dictionary brushes. Minimal but systematic starting point. |
| Value converters | `Converters/` | Boolean↔Visibility (with `Invert`), NullOrEmpty→Visibility. |
| `LinkTextBlock` control | `Controls/LinkTextBlock.cs` | RichTextBlock wrapper; splits plain text and renders clickable http/https/mailto hyperlinks; preserves line breaks; supports selection. Reused on AssignmentDetail, Assignments list, Dashboard, Announcements. |
| `PageLoader` | `Services/PageLoader.cs` | Async load/cancel lifecycle for cached singleton pages. |
| Navigation abstraction | `Services/INavigator.cs`, `Services/PageKey.cs` | ViewModels navigate without referencing shell. |
| Localization helper | `Services/L.cs`, `Strings/{en,ru,uk}/Resources.resw` | `L.T`, `L.F`, `L.Plural`, with humanized-key fallback. |
| Error mapping | `Services/ErrorMessages.cs` | Maps Google API, AI, auth, network exceptions to localized short messages without tokens/PII. |
| Date formatting | `Services/DateText.cs` | Localized relative due text (today/tomorrow/overdue/full date). |
| Calendar link builder | `Services/CalendarLinkBuilder.cs` | Builds Google Calendar event-template URLs for lessons. |
| Link text parser | `Services/LinkTextParser.cs` | Pure text → segments parser used by `LinkTextBlock`. |
| Theme service | `Services/ThemeService.cs` | Applies `RequestedTheme` to the shell and persists choice via `UiSettingsStore`. |
| UI settings store | `Services/UiSettingsStore.cs` | Small JSON preference file separate from Classroom cache. |
| Assignment item factory | `ViewModels/AssignmentItemViewModel.cs` (`AssignmentItemFactory`, `AssignmentMaterialViewModel`) | Builds shared list/detail assignment view models and material VMs from domain entities, including localized badges, work type, points, pluralized material count. |
| Converters/Helpers for data | `ViewModels/*ItemViewModel.cs` | Reusable item VMs for lessons and plan entries. |
| DI composition | `AppServices.cs`, layer `*ServiceCollectionExtensions.cs` | Central registration; no service locator inside ViewModels (except page code-behind resolving the window for picker interop). |

**Reuse gaps:** No shared `PageHeader`, `EmptyState`, `StatusBadge`, `FilterBar`, `SectionCard`, `SettingsRow`, `LoadingState`/skeleton, `InfoBanner`, or typography/spacing token resources beyond the six styles above. Each page repeats inline card layouts and `ItemsControl` templates.

---

## 6. Problems and Limitations Discovered

### 6.1 Policy / Functional Gaps

1. **[Verified][Critical for Beta policy]** `AssignmentDetailViewModel` still calls `_submissions.SubmitAsync(...)` → `AssignmentSubmissionService.SubmitAsync` → `GoogleSubmissionGateway.AddLinkAsync/AddFileAsync/TurnInAsync`. The Beta UI therefore currently attempts direct API submission (`turnIn`, `modifyAttachments`, Drive upload) instead of opening Google Classroom. This directly conflicts with `AGENTS.md` §6.1. The detail page also displays file picker/upload form and "Turn in" confirmation dialog.
2. **[Verified]** `GoogleOAuthScopes.All` still requests write scopes `classroom.coursework.me` and `https://www.googleapis.com/auth/drive.file` in this Beta snapshot. `GoogleOAuthScopes.CurrentVersion` is `3`. If Beta must not perform write operations, requesting write scopes is unnecessary permission surface. Removing them requires bumping `CurrentVersion` and forcing re-consent; scope change must be coordinated with `alpha` and shared code.
3. **[Verified]** Dashboard still shows three "Coming soon" stub cards (AI assistant, XP/achievements, Planner) despite real Assistant and Plan pages existing. They are non-interactive and misleading in demos.

### 6.2 Verified UI / Code Issues

| # | Issue | Location | Impact |
|---|---|---|---|
| 1 | Persisted theme never restored on startup | `ThemeService.Load()` has no call site; `AppServices` registers `ThemeService`, `MainWindow` calls `ApplyTo(NavView)` using default `System` | User's saved Light/Dark preference is ignored after restart (though saved on change). |
| 2 | Plan assignment entries never invoke `OpenCommand` | `PlanPage.xaml` AssignmentTemplate only renders a `HyperlinkButton` with `NavigateUri="{x:Bind ClassroomUri}"`; `PlanViewModel` sets `OpenCommand` to open `AssignmentDetailViewModel` | Clicking a plan assignment opens external Classroom rather than the app's detail view; behavior is inconsistent with assignments list. |
| 3 | Lists are non-virtualized | Every list page uses `ItemsControl` inside `ScrollViewer` | Performance/memory degrade with large numbers of courses/assignments/announcements. |
| 4 | Branding inconsistencies | Window/Welcome = "FreeTeachClass"; csproj/manifest = "Classroom Assistant"; manifest version `1.0.0.1` vs csproj `1.0.0.0`; assets are 1×1 transparent placeholders | Packaging/Store/UI identity is inconsistent; not release-ready. |
| 5 | Temporary diagnostics left in production helper | `Services/L.cs` (`TEMP DIAGNOSTICS`, writes `%TEMP%\ftc-l10n-diag.txt`) | Dead code, unnecessary temp file I/O capability, maintenance noise. |
| 6 | CI does not target `beta` | `.github/workflows/ci.yml` triggers on `main`/`develop` only; installs `microsoft-windows-app-sdk` workload (not verified in this environment where no workloads are installed yet build works via NuGet) | Beta changes may not get CI validation by default; workload step could fail or be unnecessary. |
| 7 | No UI/ViewModel/integration tests | Test projects cover Application and Infrastructure only | Navigation/theme/binding/XAML regressions rely on manual verification. |
| 8 | Singleton pages share mutable state | `AppServices` registers pages/ViewModels as singletons; `PageLoader` reloads on `Loaded` | Mainly mitigated by `LoadAsync`, but transient in-flight state/cancellation and last-message status can persist across visits. |
| 9 | No runtime language switch / no RTL | Localization follows Windows display language; layout uses fixed left/right alignments | Acceptable current limitation; document for public release. |
| 10 | Due dates interpreted in local machine time zone, not course time zone | `GoogleClassroomMapper.ToLocalDueAt` | Known documented limitation; date-only becomes 23:59:59 local. Do not silently change without API/UX review. |
| 11 | No search / global filter / command palette | Assignments and Announcements have filters only | P1 UX gap relative to Notion/Discord/Steam-inspired organization. |
| 12 | `AssignmentDetailViewModel` mixes read status and write submission flow | Same ViewModel/Page | Makes Beta policy enforcement harder; should separate the submission action cleanly. |
| 13 | Settings `OnSaveAiKeyClick` async void code-behind handlers | `SettingsPage.xaml.cs` | Existing pattern; exceptions inside viewmodel are caught, but code-behind async void remains a fragility point for redesign. |
| 14 | Dashboard auto-sync errors overwrite status only as text; no retry action | `DashboardViewModel` | Errors visible but non-actionable except Refresh button. |
| 15 | Assistant context uses only title/course/due/description/material titles (bounded prompt ≤ 6000 chars) | `AiAssistantService` | Privacy-relevant: user must understand data sent to third-party provider. Existing UI shows context banner; keep clear disclosure. |
| 16 | Docs stale relative to implementation | `docs/PROJECT_AUDIT.md` etc. | Could mislead future contributors; update after or alongside redesign (requires approval because doc edits outside this mission are not permitted now beyond this file). |

### 6.3 Build/Environment Observations

- **[Verified]** Only .NET SDK 10.0.400 is installed; libraries target `net8.0` and built successfully. This means the solution is buildable but the environment lacks a local .NET 8 SDK/runtime for running the `net8.0-windows` app outside self-contained publishing assumptions.
- **[Verified]** No Git metadata exists in this working directory, so no branch protection, diff, or rollback capability is available here.
- **[Assumption]** Real OAuth sign-in, Google Classroom API calls, and AI provider calls were not exercised; unit tests use fakes. The audit's claim of working OAuth/API is based on code inspection only in this mission.

---

## 7. Proposed FreeTeachClass Visual Identity

**[Recommendation]** All items in this section are proposals requiring approval; none are implemented.

### 7.1 Design Concept — "Calm Academic Workspace"

FreeTeachClass should feel like a **focused study workspace** rather than a generic chat client or storefront:

- **From Notion:** restrained content-first surfaces, generous whitespace, clear typographic hierarchy, quiet borders instead of heavy shadows, structured page headers and property rows.
- **From Discord:** persistent left navigation rail, grouped sections, strong selected-state indicator, compact icon+label rows, footer account/settings area.
- **From Steam:** product-like sense of place — a hero/overview area with meaningful discovery ("what needs attention"), course cards with subtle accent identity, polished state transitions and confident empty/loading states.

The identity must remain distinct: **no copied layouts, no Discord blurple, no Steam navy, no Notion monochrome clone**. FreeTeachClass uses its own **deep teal / warm paper** palette and its own **course accent glyph system**.

### 7.2 Color and Surfaces

Semantic tokens (single source of truth in `App.xaml` `ThemeDictionaries`). Approximate starting values for design review, to be validated for WCAG contrast:

| Token | Light (proposed) | Dark (proposed) | Usage |
|---|---|---|---|
| `SurfaceCanvas` | `#F7F7F4` | `#141614` | App background / page canvas |
| `SurfaceBase` | `#FFFFFF` | `#1B1E1B` | Sidebar, cards, inputs |
| `SurfaceMuted` | `#EFF1ED` | `#222622` | Secondary panels, hover fill |
| `SurfaceRaised` | `#FFFFFF` | `#272B27` | Menus, dialogs, command bar |
| `BorderSubtle` | `#E2E5DF` | `#303630` | Card and divider borders |
| `BorderStrong` | `#C9CEC6` | `#454D45` | Focused/active borders |
| `TextPrimary` | `#1A1D1A` | `#F1F3F0` | Headings/body |
| `TextSecondary` | `#535A53` | `#B2BAB3` | Metadata, captions |
| `TextTertiary` | `#7B827B` | `#8E978F` | Hints, placeholders |
| `AccentPrimary` | `#1F6F63` | `#6FCBB6` | Primary actions, selected indicators |
| `AccentHover` | `#185A50` | `#83D6C3` | Hover |
| `AccentPressed` | `#12463E` | `#5BB8A3` | Pressed |
| `OnAccent` | `#FFFFFF` | `#0C1C18` | Text/icons on accent |
| `AccentSubtle` | `#E3F1ED` | `#1D3A34` | Selected nav/item background, pills |
| `Success` | `#1E7B48` | `#67C98E` | Submitted / success status |
| `Warning` | `#9A5B00` | `#E3AB55` | Due soon / warnings |
| `Danger` | `#B4232A` | `#F17C82` | Overdue / destructive |
| `Info` | `#2A5F9E` | `#7DB4EC` | Informational banners |
| `FocusRing` | `#1F6F63` | `#8ADBCA` | Keyboard focus outer ring |

Course identity: 8 muted accent hues (`CourseAccent1..8`) used only for small course glyph/initial chips and 3 px left accents on course-scoped cards, derived from course id hash so a course keeps its color across pages. Never use course color alone to convey status.

High contrast: provide `HighContrast` resource overrides or fall back to system brushes so text/controls remain legible under Windows contrast themes.

### 7.3 Typography

Use **Segoe UI Variable** (WinUI default family) with a defined ramp; keep existing `TextBlock` styles as aliases to avoid breaking bindings.

| Role | Size / line height | Weight | Usage |
|---|---|---|---|
| Display | 28 / 36 | SemiBold | Welcome title, key stat values |
| Page title | 24 / 32 | SemiBold | Page headers |
| Section title | 17 / 24 | SemiBold | Card group headings |
| Card title | 15 / 21 | SemiBold | Assignment/course names |
| Body | 14 / 20 | Regular | Descriptions, chat, settings |
| Caption | 12 / 16 | Regular | Metadata, hints, timestamps |
| Overline/Label | 11 / 14 | SemiBold, uppercase optional | Sidebar group labels, stat labels |

### 7.4 Spacing, Radii, Elevation

- Spacing scale: **4, 8, 12, 16, 20, 24, 32, 40** (4 px base). Page padding: 24 px (desktop), 16 px (compact). Section spacing: 24 px. Card spacing: 12–16 px. Inline gaps: 6–8 px.
- Radii: **4** (inputs/badges), **8** (buttons/inner panels), **12** (cards), **16** (dialogs/hero panels). Pills: 999.
- Elevation: default cards use 1 px `BorderSubtle` and tonal surface difference — **no drop shadow**; shadows only for dialogs/flyouts/command palette.
- Layout: max content width 1120 px centered on ultra-wide windows; responsive breakpoints at ~640 px (compact) and ~1008 px (sidebar collapses to compact rail). Navigation adapts via `NavigationView` display modes (`Left` → `LeftCompact` → `Top`/minimal for very narrow windows).

### 7.5 Motion

- 150–200 ms ease-out for page content fade/slide-up on first load; 100–150 ms for hover/selection; no parallax or decorative animation.
- Honor reduced-motion setting (WinUI `UISettings.AnimationsEnabled` / theme animations); loading uses `ProgressRing` or subtle skeletons.
- Status changes announced and visually stable; no continuous pulsing except indeterminate progress.

### 7.6 Accessibility Requirements

- Text contrast ≥ 4.5:1; large text/graphics ≥ 3:1; verify all proposed palette tokens against both themes and high contrast.
- Visible keyboard focus ring (`FocusRing`), logical tab order, no keyboard traps in dialogs.
- Icon-only buttons require `AutomationProperties.Name`; meaningful headings set `AutomationProperties.HeadingLevel`.
- Minimum 32×32 px interactive targets (40×40 preferred for primary nav/actions).
- Status never conveyed by color alone: badges include text/icon; overdue uses text prefix as well as danger color.
- Respect system text scaling (avoid fixed heights for text containers; use `TextWrapping`, `MaxLines` where appropriate).
- Screen-reader announcements for async load completion/errors (live region or `AutomationPeer` equivalent in WinUI).
- Localized strings for all new labels in en/ru/uk; no hard-coded user-visible English (existing `LinkTextBlock`/dialogs use resources; fix any new copy accordingly).
- Dialogs (`ContentDialog`) must set `XamlRoot` and support Escape/close; focus returns to invoking control.

---

## 8. Proposed Navigation and Page Hierarchy

### 8.1 Shell

- Keep `NavigationView` as the accessible shell host (preserves Windows conventions) but restructure it:
  - Custom pane header: FreeTeachClass mark + product name; compact product glyph when collapsed.
  - **Grouped destinations** with visible group labels (`Workspace`, `Classroom`, `Tools`), matching Discord/Notion organizational clarity without copying them.
  - Persistent footer: account chip (initials/avatar + name, click → Settings) and Settings item.
  - Add a top **command bar** inside the content area (`PageHeader`): page title, optional subtitle/context, page-specific primary action (e.g., Refresh), global search entry point (when implemented), and a subtle sync-state pill.
  - `PaneDisplayMode="Auto"`: expanded left pane (~248 px) on wide windows, compact icon rail (~64 px) on narrower windows; tooltips/localized automation names on compact items.
- Preserve `PageKey` enum values (`Welcome, Dashboard, Courses, Assignments, AssignmentDetail, Announcements, UpcomingLessons, Plan, Assistant, Settings`) so navigation logic and bindings stay intact. Add new keys only additively if a course detail page is approved later.
- Selected-state treatment: `AccentSubtle` rounded pill background + 3 px `AccentPrimary` leading bar + semibold text; hover `SurfaceMuted`; clear keyboard focus.

### 8.2 Page Hierarchy (Initial Redesign — no new feature pages unless approved)

```
Welcome (pre-auth, full-window focused state; no sidebar)

Main shell
├─ Workspace
│  ├─ Home (DashboardPage)            ← default landing after auth
│  ├─ Plan (PlanPage)                 ← timeline of confirmed lessons + assignments
│  └─ Assignments (AssignmentsPage)
│       └─ Assignment detail (AssignmentDetailPage)  [not a sidebar item; has Back]
├─ Classroom
│  ├─ Courses (CoursesPage)           ← course cards; future: course detail hub (P1, separate approval)
│  ├─ Announcements (AnnouncementsPage)
│  └─ Lessons (UpcomingLessonsPage)   ← detected lesson invitations: confirm/edit/dismiss
├─ Tools
│  └─ Assistant (AssistantPage)
└─ Footer
   ├─ Account/Profile summary → Settings
   └─ Settings (SettingsPage)
```

**Page intent after redesign:**

- **Home:** Feels like a personal workspace overview rather than a stats dump.
  - Header: greeting with user name, last sync caption, sync state pill/refresh.
  - "Needs attention" band: due today / overdue assignments with clear priority; if none, a calm positive empty state.
  - Compact overview strip: courses, active assignments, nearest deadline (real data only).
  - Two-column/responsive layout on wide windows: today/upcoming list (primary) + quick links/shortcuts to Plan, Assistant, Courses. Remove the three "Coming soon" cards entirely; do not replace with fake controls. Optional real "Open Assistant" / "Open Plan" shortcuts are acceptable because those features exist.
  - Course cards row with accent glyphs (from synced data) linking to filtered Assignments for that course (requires navigation parameter support in implementation; can be phase-later if not in phase 3).
- **Courses:** cleaner card grid/list with course accent chip, name, section/room metadata, assignment count; card click navigates to Assignments pre-filtered by course (no new page required; avoid non-interactive affordances). Future P1: dedicated course detail page with tabs (Assignments / Announcements / Materials / Topics) only if approved.
- **Assignments:** header + responsive filter bar (collapsible filter panel on narrow windows), clear active-filter summary, virtualized list (`ListView`/`ItemsRepeater`), empty and filtered-empty states distinguished, consistent status badges, due date emphasis rules.
- **Assignment detail:** header with Back, title, course chip, metadata row, status pill; primary action **"Open in Google Classroom"** (external submission; see §10) with helper text that submission happens on Google Classroom; keep read-only submission status/attachments/grade display and Refresh; Ask AI secondary action; Description and Materials surfaces as clean Notion-like sections; **remove file picker, link entry, and "Turn in" controls in Beta.**
- **Announcements:** filter bar (course), cards with author/date hierarchy, linkified text, materials chips/rows, external "Open in Classroom".
- **Lessons:** clarify distinction between auto-detected drafts and confirmed lessons; status badges with icon+text; link/calendar actions; edit dialog polished and accessible.
- **Plan:** unified chronological timeline with date group headers (Today, Tomorrow, Later, Undated excluded), distinct lesson vs assignment glyph/accents, overdue state; make assignment entries open `AssignmentDetailPage` via existing `OpenCommand` while keeping direct external link as secondary action; keep lesson link/calendar actions.
- **Assistant:** chat-first layout with clear provider status, setup banner when no key, context chip when attached to an assignment, quick prompt chips, scrollable message history with distinct user/assistant surfaces, composer anchored at bottom, cancel/loading states, privacy note. Keep conversation in memory (do not imply persistence). Streaming only in later phase where provider support is verified.
- **Settings:** grouped settings sections (Account, Appearance, AI Provider, Data & Sync, About) using a consistent card/row structure; inline validation/status feedback; sign-out confirmation dialog; preserve all existing capabilities.
- **Welcome:** branded, calm sign-in experience; clear "Continue with Google" button; explicit explanation of requested permissions and privacy; configuration hint when OAuth client isn't configured.

### 8.3 Navigation Behavior Rules

- Back from `AssignmentDetailPage` returns to Assignments (existing behavior). Later optional: return to originating list (Dashboard/Plan/Assignments) via parameter. **[Recommendation]** implement origin-aware back in a later phase; preserve existing default meanwhile.
- Refresh/sync state visible in page header without blocking content; cached content shown first, then updated.
- Every page shows loading, empty, error, and populated states consistently via shared components.

---

## 9. Proposed Reusable Design System

### 9.1 Token Layer (`App.xaml` resource dictionaries)

Create (incrementally, in Beta App layer only):

- `ThemeDictionaries` Light/Dark/HighContrast with all semantic brushes from §7.2 (and retain aliases for existing keys `CardBackgroundBrush`, `CardBorderBrush`, `SubtleTextBrush`, `WarningTextBrush`, `SuccessTextBrush` to avoid breaking existing pages during migration).
- Spacing/radius constants as `Thickness`/`CornerRadius` resources where XAML supports them (`Thickness` resources are usable via `{StaticResource}`); document usage values inline otherwise.
- Typography styles replacing/aliasing existing styles: `PageTitleStyle`, `SectionTitleStyle`, `CardTitleStyle`, `BodyTextStyle`, `CaptionTextStyle`, `StatValueStyle`, plus new `OverlineTextStyle`, `LinkTextStyle`.

### 9.2 Component Inventory

| Component | Purpose | Notes |
|---|---|---|
| `PageHeader` | Consistent page top: title, optional subtitle/breadcrumb, actions slot | Replaces ad-hoc header Grids across pages; supports back button for detail pages. |
| `AppCard` style / `SectionCard` | Standard surface container (border, radius, padding) | Evolve existing `CardStyle`; optional header/action slots via control or headered Border pattern. |
| `StatusBadge` | Text + optional icon, semantic color (success/warning/danger/info/neutral) | Never color-only; used for submitted/overdue/new/returned/lesson status. |
| `EmptyState` | Icon/glyph, title, description, optional action | Distinguishes true empty vs filtered-empty. |
| `ErrorBanner` / notice pattern | InfoBar wrapper for warning/error/status with optional action (Retry, Open Settings) | Preserve existing warning text role but make actionable. |
| `FilterBar` | Responsive filter controls (course/topic/status/sort) with clear-filters action | Reused on Assignments, Announcements, Plan (future). |
| `ListRow` / list card templates | Shared card row for assignment/course/announcement/lesson | Use `ListView` + `ItemsRepeater`/DataTemplates for virtualization. |
| `MaterialList` | Consistent rendering of materials/attachments (link vs non-link, kind label, host) | Extracted from current assignment/announcement templates. |
| `CourseGlyph` | Initials/color chip derived from course id | Provides course identity without icons/assets per course. |
| `LoadingSkeleton` / busy pattern | Subtle skeleton rows or progress ring overlay | Keep content visible when refreshing cached data. |
| `MetaRow` | Inline metadata with separators, wrap-safe | Due date, work type, points, course. |
| `SettingsRow` | Label + control + help text layout | Settings page consistency. |
| `SyncStatusPill` | Last sync + busy/error indicator | Shell/header status, localized. |

Existing reusable components retained: `LinkTextBlock`, converters, `PageLoader`, `L`, `DateText`, `CalendarLinkBuilder`, `LinkTextParser`, `ErrorMessages`, `AssignmentItemFactory` (may be refined without changing domain behavior).

### 9.3 Implementation Conventions

- Keep business logic in Application/Domain/Infrastructure; UI components bind to ViewModels only; no direct Google calls from UI.
- New shared UI controls live in `src/FreeTeachClass.App/Controls` or resource dictionaries under `src/FreeTeachClass.App/Themes`/`Styles` (new folders only during implementation with approval).
- Use `x:Bind` in data templates, `Mode=OneWay` for dynamic viewmodel properties; set `x:DataType` for compiled bindings.
- All user-visible strings added to all three `.resw` files (en/ru/uk) with matching keys; use `L.T`/`L.F` in code and `loc:L.T` in XAML.
- Page-level DataTemplates should be moved to shared resources only when reused; avoid premature abstraction.
- Keep Page/ViewModel singleton registration pattern unless a concrete stale-state bug requires changing it; if pages need parameters, add explicit reset/init methods rather than hidden state.

---

## 10. Google Classroom Submission Redirection Behavior (Beta Policy)

This section defines the exact intended Beta behavior and implementation approach for approval. **Not implemented in this mission.**

### 10.1 Product Behavior

1. **No submission writes from Beta.** The application must never call `turnIn`, `modifyAttachments`, or Drive file upload for submission in this branch. Remove the file picker, link entry, upload form, and "Turn in" confirmation from the Beta assignment detail UI.
2. **Primary submission action = open in Google Classroom.**
   - On `AssignmentDetailPage`, show a clearly labeled action such as **"Open in Google Classroom"** (en/ru/uk resources), with a caption explaining that submission is completed on the Google Classroom website (e.g., "You'll submit this work on Google Classroom.").
   - Action visibility/enabled state: enabled only when a valid assignment link exists; if missing/invalid, show an understandable inline warning (do not display a fake success state, do not fabricate a URL, keep button disabled or hidden with the message visible).
   - Use the official `Assignment.AlternateLink` returned by Google Classroom as the target. Do not synthesize Classroom URLs from course/work ids.
   - Open in the system default browser using a validated absolute URI (existing `HyperlinkButton.NavigateUri` pattern or `Launcher.LaunchUriAsync`); validate before launch:
     - `Uri.TryCreate(value, UriKind.Absolute, ...)`
     - scheme must be `https`
     - host restricted to official Google Classroom host (expected `classroom.google.com`; include `www.classroom.google.com` only if observed from Google — document allowlist). **[Assumption]** Google returns `https://classroom.google.com/...` alternate links; verify with real data before release.
     - If validation fails, treat as missing link and show fallback message.
3. **Verification of work being submitted is user's action.** Do not show a success toast or state implying FreeTeachClass turned in the work. After returning to the app, the status shown remains whatever Google reports on next read/refresh. A non-blocking hint like "Status refreshes when you sync" is acceptable.
4. **Read-only submission status remains.** Keep loading the student's current submission state/attachments/grades on `AssignmentDetailPage` (existing read path `IAssignmentSubmissionService.GetAsync` → `GoogleSubmissionGateway.GetStudentSubmissionAsync`, `studentSubmissions.list` with `userId="me"`). This is not a write operation and preserves status viewing (P0 requirement). If no submission exists yet, show "Not turned in" style status and still offer the external Classroom action if `AlternateLink` exists.
5. **Other work types** (short-answer questions, multiple-choice): same external-open behavior using `AlternateLink`; remove the old API-only notice wording that frames API submission as normal and website as fallback.
6. **After-the-fact web fallback behavior** in `AssignmentDetailViewModel` (warnings tied to `SubmissionFailureKind`, `ShowWebFallback`) becomes obsolete for Beta's primary path; replace with a single link-availability state and clear messaging. Keep shared exception types/gateways intact.
7. **Shared code preservation:** Do **not** delete `AssignmentSubmissionService`, `ISubmissionGateway`, `GoogleSubmissionGateway`, `SubmissionException`, related domain entities, or `AssignmentSubmissionServiceTests`. They remain shared foundation for Alpha and future reconsideration. Beta simply stops invoking the write methods from its UI and stops requesting write scopes.

### 10.2 Proposed Technical Enforcement (Implementation Phase, subject to approval)

- **UI/ViewModel:** remove `SubmitAsync`, submission file/link state, and `IAssignmentSubmissionService.SubmitAsync` usage from `AssignmentDetailViewModel` (or split a Beta read-only status surface from any legacy submission state). Keep `GetAsync` for status loading.
- **App layer isolation:** Beta UI keeps its own external link resolution. Recommended: add a small pure helper in Application (e.g., `ClassroomLinkResolver`) that returns a validated `Uri?` for `AlternateLink`, so it is unit-testable in `FreeTeachClass.Application.Tests` without WinUI. This is additive and shareable; no behavior change for Alpha unless adopted.
- **OAuth scopes:** Beta should stop requesting `classroom.coursework.me` and `drive.file` once direct submission and Drive upload are removed from Beta. Because `GoogleOAuthScopes` is shared and token scope versioning is persisted (`CurrentVersion = 3`), changing scopes requires:
  - confirming how `alpha` depends on these scopes before editing shared code;
  - bumping `GoogleOAuthScopes.CurrentVersion` (e.g., to 4) so existing tokens are cleared and users re-consent once;
  - updating scope documentation/comments and any related tests;
  - if branches must differ here, introduce a Beta-specific scope policy at the App composition/config layer rather than diverging shared classes silently.
- **Strings:** replace obsolete submission-form resource keys with Beta-appropriate external action/explanation/error strings in en/ru/uk. Keep shared/unused keys only if referenced elsewhere; remove obsolete keys only with approval (cleanup phase).
- **Tests:** add unit tests for alternate-link validation (valid https classroom link, invalid/missing/other-host/non-https rejected, no URL fabrication) and keep existing `AssignmentSubmissionServiceTests` intact and passing.

### 10.3 Failure / Edge Behavior

| Condition | Beta behavior |
|---|---|
| Valid `AlternateLink` present | Primary action opens link in default browser; caption says submission happens in Google Classroom. |
| `AlternateLink` missing or invalid | Button disabled (or action area shows warning); localized message: "This assignment doesn't include a Google Classroom link. Open Classroom directly to submit it." No fabricated URL, no success state. |
| User cancels browser / returns without submitting | No state change in app; status remains unchanged until next refresh/sync; no error shown as if submission failed. |
| Submission detail read fails (network/auth) | Existing error handling style: show status failure message, still allow opening Classroom link if valid; no crash. |
| Signed-out / token expired | Existing auth/error flow; sign-in required before assignment data is accessible. |

---

## 11. Alpha/Beta Compatibility Considerations

**[Verified from AGENTS.md and current repo; branch comparison not possible]**

- `alpha` (Classroom Assistant) and `beta` (FreeTeachClass) share the codebase foundation: Domain, Application, Infrastructure, tests. UI shell/views/styles belong to Beta's redesign path.
- **Shared foundation to preserve and avoid forking unnecessarily:**
  - Domain entities/enums/abstractions.
  - Application services: auth, sync, dashboard, filters, AI assistant, lesson parsing/merging, submission service (kept for Alpha).
  - Infrastructure: Google auth/data/submission/Drive, DPAPI/JSON stores, AI clients.
  - Test projects and existing 124 tests.
- **Beta-specific presentation work (App project):**
  - `App.xaml` theme dictionaries/styles, new reusable controls (`Controls/`, theme resource folders), shell (`MainWindow.xaml/.cs`), pages/views/XAML, App ViewModels, App services (`ThemeService`, diagnostics cleanup, UI settings if extended), localization strings in the shared App resource files.
- **Shared-change rules during implementation:**
  - Prefer additive interfaces/helpers; avoid renaming existing public types, namespaces, resource keys used by both branches.
  - Any change to shared Application/Infrastructure behavior (especially OAuth scopes, sync, cache format, submission service) must be evaluated for Alpha compatibility, kept minimal, documented, and covered by tests.
  - Do not move Beta ViewModels into Application layer as part of redesign (current project convention keeps ViewModels in App; avoid architectural churn and branch merge conflicts).
  - Do not delete shared submission infrastructure because Beta doesn't use it.
  - Localization `.resw` files: keep existing keys stable; add new keys in all 3 languages; coordinate key removals carefully if alpha shares them.
  - Avoid changing cache/domain record shapes unless required; if adding fields, keep JSON backward-compatible (defaults/nullable) and update tests.
- **Branch workflow recommendation:** Since Git metadata is absent and `alpha` cannot be inspected, before implementation restore the repo and verify `beta` branch, create a clean baseline commit/checkpoint (with user authorization), and review any shared-file changes against `alpha` before approval/merge.

---

## 12. Incremental Implementation Phases

Each phase must be small, reviewable, buildable, testable, and preserve existing functionality. No phase starts without explicit approval.

### Phase 0 — Safety Baseline & Beta Policy Alignment (No Visual Redesign Yet)

**Goal:** Make Beta compliant with AGENTS.md policy and stabilize known defects before visual work.

1. Restore Git metadata / verify `beta` branch and baseline commit (environment fix, no source change).
2. Implement Beta external-submission policy in `AssignmentDetailViewModel`/`AssignmentDetailPage`: remove direct API submission UI and calls; replace with validated `AlternateLink` open action + localized explanation and missing-link warning; preserve read-only status loading.
3. Add pure `ClassroomLinkResolver` helper + unit tests for validation cases.
4. Review/remove Beta OAuth write scopes (scope version bump; coordinate Alpha compatibility).
5. Fix startup theme restore (`ThemeService.Load()` call during app initialization) and verify persistence.
6. Remove temporary diagnostics code from `L.cs`.
7. Remove stale Dashboard "Coming soon" stub cards/keys (or replace with real links in Phase 3; simplest is remove in Phase 0 to avoid misleading UI).
8. Add/refresh automated test coverage where pure logic allows; keep all existing tests.

**Exit criteria:** No code path in Beta UI can invoke `turnIn`/`modifyAttachments`/Drive upload; assignment detail offers Classroom external link; all 124 existing tests plus new link tests pass; solution builds; no placeholder stubs in Dashboard.

### Phase 1 — Design Tokens & Reusable Components

**Goal:** Establish the Beta visual system without changing page structure wholesale.

1. Add semantic color brushes (Light/Dark/HighContrast) + keep legacy brush aliases.
2. Add typography styles, spacing/radius conventions, focus visuals.
3. Introduce shared styles/controls: `PageHeader`, `SectionCard` (evolved Card), `StatusBadge`, `EmptyState`, `ErrorBanner`, `FilterBar` shell, `MaterialList`, `CourseGlyph`, `SettingsRow`, loading/status primitives.
4. Add all new localization keys in en/ru/uk.
5. Apply design system to one low-risk page first (e.g., Courses or Announcements) as a validated reference.

**Exit criteria:** Build passes; reference page uses new system; light/dark/high-contrast visual verification; existing behaviors unchanged.

### Phase 2 — Shell, Navigation & Welcome

**Goal:** Deliver the recognizable FreeTeachClass shell.

1. Restyle `NavigationView` shell: footer account/settings, grouped menu labels, selected/hover/focus states, compact/expanded responsive behavior.
2. Add content-area `PageHeader` host/command bar conventions; sync status indicator; Settings navigation retained.
3. Redesign `WelcomePage` per new identity while preserving sign-in flow/errors/hints.
4. Verify all `PageKey` navigation paths, startup restore, detail page navigation and back behavior; ensure PageLoader cancellation works.

**Exit criteria:** All destinations reachable on wide and narrow windows; keyboard navigation/focus visible; startup, sign-in flow and restore unchanged.

### Phase 3 — Core P0 Pages Redesign

**Goal:** Apply design system consistently across primary workflows (one page per reviewable change).

Suggested order and specific work:

1. **Dashboard:** New overview layout; remove stubs; real "needs attention"/today list with navigation; stats; sync status; empty/loading/error states.
2. **Assignments:** Filter bar, virtualized list, badges, empty states, navigation to detail.
3. **Assignment Detail:** Redesigned header/meta/sections; external Classroom submission primary action per §10; read-only status display; Ask AI; description/materials.
4. **Courses:** Card layout with course glyph/counts; optionally click-to-filter Assignments (if approved behavior).
5. **Announcements:** Filter bar, cards, materials, external link.
6. **Lessons:** Status-badge cards, actions, accessible edit dialog.
7. **Plan:** Chronological grouped timeline; fix assignment entries to invoke `OpenCommand`; retain lesson links/calendar and overdue display.

**Exit criteria:** Each page's existing features verified manually and by build/tests; no direct submission; localization complete; light/dark checked; accessibility basics pass.

### Phase 4 — Settings, Assistant & P1 Polish

1. Redesign `SettingsPage` with consistent grouped rows; confirm dialogs; preserve all AI key/settings/theme/data/sign-out behavior.
2. Redesign `AssistantPage`: chat layout, provider status, context chip, quick prompts, composer, loading/cancel/privacy messaging; keep in-memory history and no unverified streaming.
3. Add P1 polish as approved: loading skeletons, actionable error banners/retry, search/filter improvements, course-scoped deep links, optional virtualization tuning, accessibility audit fixes, localization review.

**Exit criteria:** Feature parity verified; no regressions; manual accessibility and theme checklist complete; all tests green.

### Phase 5 — Release Readiness (Only After Redesign Approval / Trivia Fixes)

1. Branding cleanup: package identity/display name/version alignment, real logo/assets, About/version info (requires explicit approval; may touch shared packaging config).
2. CI updates: include `beta` branch triggers, verify Windows App SDK workload step, add test/package verification; MSIX generation confirmation.
3. Update stale documentation (`PROJECT_AUDIT.md` history note or add current architecture/design-system/feature docs) per AGENTS documentation requirements.
4. Optional P2 exploratory work (separate approval): AI streaming, calendar sync, dedicated course detail hub, external AI agents; each evaluated against risk and provider capability.

---

## 13. Files and Components Likely to Be Affected

**[Recommendation]** expected touch list per workstream (none changed in this mission except this document):

### App shell, theme, design system

- `src/FreeTeachClass.App/App.xaml`, `App.xaml.cs`
- `src/FreeTeachClass.App/MainWindow.xaml`, `MainWindow.xaml.cs`
- `src/FreeTeachClass.App/AppServices.cs`
- `src/FreeTeachClass.App/Services/ThemeService.cs` (startup load), `Services/L.cs` (remove temp diagnostics), `Services/PageKey.cs` (only if new pages added), `Services/PageLoader.cs` (if lifecycle tweaks needed), `Services/ErrorMessages.cs` (new messages if needed)
- `src/FreeTeachClass.App/Controls/*` (new shared controls alongside `LinkTextBlock.cs`)
- Potential new resource/style folders under `src/FreeTeachClass.App/` (theme dictionaries/styles) — new files, no restructuring without approval
- `src/FreeTeachClass.App/Strings/{en,ru,uk}/Resources.resw` (all new/modified strings)
- `src/FreeTeachClass.App/Converters/*` (only if new converters needed)

### Beta UI pages / viewmodels (redesign + policy)

- `Views/WelcomePage.xaml(.cs)`, `Views/DashboardPage.xaml(.cs)`, `Views/CoursesPage.xaml(.cs)`, `Views/AssignmentsPage.xaml(.cs)`, `Views/AssignmentDetailPage.xaml(.cs)`, `Views/AnnouncementsPage.xaml(.cs)`, `Views/UpcomingLessonsPage.xaml(.cs)`, `Views/PlanPage.xaml(.cs)`, `Views/AssistantPage.xaml(.cs)`, `Views/SettingsPage.xaml(.cs)`
- `ViewModels/*` corresponding files; notably `AssignmentDetailViewModel.cs` (remove direct submission path, external link state), `DashboardViewModel.cs` (real overview, remove stubs), `PlanViewModel.cs`/`PlanAssignmentItemViewModel.cs` (timeline grouping/fix open command), `SettingsViewModel.cs`, `AssistantViewModel.cs`, `UpcomingLessonsViewModel.cs` (only if UI behavior adapted)
- `ViewModels/AssignmentItemViewModel.cs` (shared list/detail factory presentation refinements, preserving domain mapping)

### Shared Application / Infrastructure (minimal, test-backed, strict approval)

- Potential additive `FreeTeachClass.Application` helper for Classroom link resolution (new file) + tests in `tests/FreeTeachClass.Application.Tests`.
- `src/FreeTeachClass.Infrastructure/Google/GoogleOAuthScopes.cs` (Beta scope removal + version bump — coordinate Alpha compatibility) and perhaps OAuth options/scope tests in `tests/FreeTeachClass.Infrastructure.Tests`.
- Do **not** modify/delete: `AssignmentSubmissionService.cs`, `ISubmissionGateway.cs`, `GoogleSubmissionGateway.cs`, submission domain entities, existing submission tests (unless approval for additive Beta read abstraction is granted).
- Domain, sync, cache, AI, storage: expected **no changes** during redesign; if needed, additive and tested.

### Packaging / CI / Docs (later phase, explicit approval)

- `src/FreeTeachClass.App/FreeTeachClass.App.csproj`, `Package.appxmanifest`, `Assets/*` (branding/version/assets)
- `.github/workflows/ci.yml` (branch triggers/workload verification/packaging)
- `docs/*` (update stale docs / add design system & current feature documentation)

---

## 14. Risks and Regression Prevention

| Risk | Likelihood | Impact | Prevention / Mitigation |
|---|---|---|---|
| No Git metadata → no diff/rollback/branch safety | High (currently certain) | High | Restore Git repo/checkout and baseline before implementation; do not start code changes until resolved. |
| Beta submission policy change breaks status viewing or detail page | Medium | High | Separate read-only status path (`GetAsync`) from removed write path; manually verify turned-in/returned/not-turned-in/no-submission states; keep gateway/service intact. |
| OAuth scope removal forces re-consent / breaks existing sessions | High (expected once) | Medium | Bump `GoogleOAuthScopes.CurrentVersion`, plan UX messaging, test sign-in/restore/sign-out, coordinate with Alpha; do not change scopes without approval. |
| Shared-file changes create Alpha merge conflicts | Medium | High | Keep changes App/Beta-specific where possible; additive shared helpers only; document every shared edit; compare with Alpha before merge. |
| UI redesign breaks `x:Bind` or renamed resources | Medium | Medium | Compile after each page; keep legacy brush/style aliases during migration; do not rename existing resource keys until all references migrated; test en/ru/uk. |
| Singleton page/ViewModel stale state or navigation bugs | Medium | Medium | Preserve `PageLoader` cancellation pattern; reset transient state in `Show`/`LoadAsync`; test navigation loops and rapid switching; hidden detail page check. |
| Theme/contrast/accessibility regressions | Medium | Medium | Validate palette for contrast in light/dark/high contrast; keyboard navigation checks; AutomationProperties on new controls; test text scaling. |
| External link security/validation flaw | Low–Medium | High | Strict absolute HTTPS + approved host validation; unit tests; never fabricate URLs; never auto-navigate without explicit user click. |
| Virtualized list changes lose item command wiring | Medium | Medium | Keep per-item command pattern inside item VM (as existing); verify DataTemplate bindings with `x:DataType`; manual smoke of filters/sorting. |
| Performance regressions from many controls/styles | Low | Medium | Reuse resources, avoid nested scrollviewers, use virtualization for long lists; measure startup/page load manually. |
| Localization keys missing in some languages | Medium | Low–Medium | Add keys to all 3 `.resw` files in same change; parity check script/manual diff (currently 245 keys each). |
| CI doesn't run on `beta`; workload step failure | High (verified config gap) | Medium | Update triggers and verify workflow in a branch environment (separate approved phase); run local build/tests as in §15. |
| MSIX packaging/branding issues (placeholder assets, identity mismatch, version mismatch, signing) | High for release | Medium | Treat as Phase 5 release-gating work; real assets, aligned identity/version, signing procedure; verify publish command. |
| AI context privacy concerns / provider errors | Low–Medium | Medium | Keep explicit context banner and user-triggered sends; no automatic context upload; error messages avoid PII; document provider behavior. |
| Time-zone due-date behavior changes unintentionally | Low | Medium | Do not alter mapper time-zone semantics during visual redesign; if addressed later, add tests and document behavior change. |
| MSIX/publish file locks (`clrjit.dll`) documented earlier | Low | Low | Close running app; clean `bin/obj` if needed; verify packaging in dedicated phase. |

**General safety rules for implementation:** one page/component per reviewable change; build and run all tests after each change; never weaken or delete existing tests; never add placeholder controls that look functional; preserve all existing feature paths not explicitly redesigned; no direct commits/pushes without authorization.

---

## 15. Build and Testing Strategy

### 15.1 Commands (Verified Available Here)

```powershell
# Build solution (all six projects)
dotnet build FreeTeachClass.slnx --configuration Release

# Build App explicitly (verified in this mission: succeeded, 0 warnings/errors)
dotnet build src\FreeTeachClass.App\FreeTeachClass.App.csproj --configuration Release

# Unit tests (verified: 81 passed)
dotnet test tests\FreeTeachClass.Application.Tests\FreeTeachClass.Application.Tests.csproj --verbosity minimal

# Infrastructure tests (verified: 43 passed)
dotnet test tests\FreeTeachClass.Infrastructure.Tests\FreeTeachClass.Infrastructure.Tests.csproj --verbosity minimal

# All tests
dotnet test FreeTeachClass.slnx --verbosity minimal
```

Environment caveats: only .NET SDK 10.0.400 is installed; no .NET 8 runtime and no `dotnet workload` installed, yet `net8.0` libraries and WinUI App restored/built successfully from NuGet. If package restore offline is needed in future, ensure NuGet cache or network.

### 15.2 Automated Test Strategy

- **Preserve all 124 existing tests unchanged.**
- Add pure unit tests in `FreeTeachClass.Application.Tests` for:
  - Beta Classroom link resolution (valid `https://classroom.google.com/...`, non-https, other host, empty/null/malformed; no fabricated URLs).
  - Any new pure mapping/merge logic (e.g., Plan timeline grouping if extracted to a pure helper).
- Add Infrastructure tests if OAuth scope configuration changes (existing `GoogleOAuthOptionsTests`/OAuth tests untouched; scope version assertions if added).
- **No UI test project exists.** Do not create one in initial phases without approval; ViewModels live in WinUI App project (`net8.0-windows`) and cannot be referenced by current `net10.0` test projects. If the link helper is added to Application, it is testable without UI dependencies.
- Optional later: evaluate WinUI UI test tooling / accessibility automation as separate initiative.

### 15.3 Manual Verification Checklist (per phase / before approvals)

1. **Startup/auth:** launch app, Welcome shows when signed out; configuration hint when OAuth env/config missing; sign-in opens browser and returns to Dashboard; silent restore works; sign-out returns to Welcome and clears cache.
2. **Core data:** Courses, Assignments (all filters/sorts), Assignment Detail (status for turned-in/returned/not-turned-in; materials/links; description; Ask AI context), Announcements (course filter, links), Lessons (draft confirm/dismiss/edit/validation), Plan (chronological merge, overdue display, lesson links/calendar links, assignment open action), Dashboard (counts, today list, refresh, auto-sync stale case).
3. **Beta submission policy:** Assignment Detail has no file picker/link input/turn-in form; clicking external Classroom action launches default browser with `AlternateLink`; missing/invalid link shows warning and no fake URL/success; no `turnIn`/`modifyAttachments`/Drive upload occurs (verify by code inspection and network/log observation if possible).
4. **Settings/AI:** theme System/Light/Dark applies and persists across app restart (after fix); AI provider switch, model/base URL, save/test/delete key status, validation messages; refresh data; sign out.
5. **Visual/accessibility:** light/dark/high-contrast screenshots for each page; window widths wide/medium/narrow (pane expanded/compact); keyboard-only traversal and focus rings; screen reader names on interactive controls; text scaling; all 3 languages (en/ru/uk) key parity and no raw keys.
6. **Packaging (later phase):** MSIX publish command, manifest validation, unpack check, unsigned dev package; note signing/assets are release prerequisites.

### 15.4 CI Strategy (Future Approved Change)

- Current workflow `.github/workflows/ci.yml` builds Release and runs both test projects on `windows-latest` with .NET 10 SDK, but only on `main`/`develop`. During an approved later phase, update branch triggers to include `beta` (and coordinate `alpha` policy), verify whether `dotnet workload install microsoft-windows-app-sdk` is valid/needed (this environment built without workloads), and keep artifact uploads. Do not change CI in this mission.

---

## 16. Unresolved Questions for Approval

1. **Git/workspace:** Where is the actual Git repository for `beta`, and what is the intended baseline commit? The current folder has no `.git`; branch/alpha verification is blocked until provided.
2. **Scope policy:** Should Beta remove `classroom.coursework.me` and `drive.file` from OAuth scopes (requires re-consent and shared-code coordination with Alpha), or only remove the Beta UI write path while leaving scopes unchanged initially?
3. **External link host allowlist:** Confirm restricting `AlternateLink` to `https://classroom.google.com/...` (and whether `www.classroom.google.com` should be accepted). Verify against a real Google Classroom `AlternateLink` before release.
4. **Dashboard stub cards:** Remove the three "Coming soon" cards immediately in Phase 0, or keep space until Phase 3 real shortcuts exist? (Recommendation: remove in Phase 0 to avoid misleading UI.)
5. **Course navigation:** Should clicking a course card pre-filter the Assignments page (proposed), or should a separate Course Detail page be planned as P1 feature work? (Recommendation: pre-filter first; course detail hub only with separate approval.)
6. **Back navigation origin:** Should Assignment Detail back button later return to the originating page (Dashboard/Plan/Assignments) instead of always Assignments? (Low-risk enhancement; confirm.)
7. **Branding/packaging:** Is Phase 5 the right time to rename package manifest/display properties and replace placeholder assets, and what final publisher/identity should be used?
8. **CI update approval:** Is editing `.github/workflows/ci.yml` (beta triggers/workload step) approved as part of a later phase, given current mission restrictions?

---

## 17. Approval Gate

**No application source code, project configuration, dependencies, Google API behavior, or other files were modified. The only repository change is this document (`docs/BETA_REDESIGN_PLAN.md`).**

Implementation must not begin until explicit approval of this plan (including decisions on the unresolved questions above). Upon approval, work should proceed incrementally starting with Phase 0, with build and test verification reported after each step.
