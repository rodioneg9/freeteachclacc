# FreeTeachClass Beta — Phase 0 Implementation Report: Submission Removal

**Date:** 2026-12-16  
**Product:** FreeTeachClass (Beta)  
**Scope:** Phase 0 — disable direct assignment submission and replace it with a validated "Open in Google Classroom" action  
**Repository change in this mission:** Phase 0 source, resource and test changes plus this report only. No Git investigation or modification was performed. No Alpha workspace was accessed or modified.

---

## 1. Changes implemented

- Removed the entire direct-submission workflow from the Beta assignment detail screen:
  - File picker button and `FileOpenPicker` flow.
  - Selected-file list and remove-file action.
  - Optional link text box.
  - Upload/attach controls.
  - "Turn in" / submit button.
  - Direct-submission confirmation `ContentDialog`.
  - API-only and failure-driven web-fallback submission UI behavior.
- Removed the corresponding submission write state and methods from `AssignmentDetailViewModel` (`SubmissionFileViewModel`, `SelectedFiles`, `AddFiles`, `RemoveFile`, `SubmitAsync`, submission inputs, submit enablement and web-fallback flags).
- Kept the read-only submission status path intact:
  - `AssignmentDetailViewModel.LoadSubmissionAsync` → `IAssignmentSubmissionService.GetAsync` → `GoogleSubmissionGateway.GetStudentSubmissionAsync`.
  - Read-only status text for checking, failed, turned in, late, returned, returned for revision, not turned in, and no submission.
  - Existing attachments list, grade/draft-grade display, and warning display.
  - Ask AI and Back actions remain.
- Added an official-link primary action:
  - "Open in Google Classroom" button, localized in en/ru/uk.
  - Caption explaining that work is turned in on the Google Classroom website and FreeTeachClass does not submit assignments.
  - Status-refresh hint explaining that status comes from Google and updates when the assignment is reopened.
  - Missing-link and invalid-link localized warnings; the action is disabled and no browser launch occurs for either case.
- Added `ClassroomLinkResolver` in the Application layer to validate official Google Classroom links before they are exposed or opened.
- Applied the same validated link policy to assignment and announcement Classroom links; the Plan view continues to reuse the assignment item's validated link.
- Added localization keys to all three resource files (`en`, `ru`, `uk`) with full key parity.
- Added automated tests for URL validation, read-only submission lookup delegation, `AlternateLink` mapping and OAuth read-scope invariants.
- Reviewed OAuth scopes only; did not modify shared OAuth scope configuration (see section 5).

---

## 2. Files modified

### Created

| File | Purpose |
|---|---|
| `src/FreeTeachClass.Application/Services/ClassroomLinkResolver.cs` | Pure, additive validator for official HTTPS Google Classroom links. |
| `tests/FreeTeachClass.Application.Tests/ClassroomLinkResolverTests.cs` | Unit tests for accepted and rejected links. |
| `tests/FreeTeachClass.Infrastructure.Tests/GoogleOAuthScopesTests.cs` | Invariant tests that read-only scopes are still requested. |
| `docs/PHASE_0_IMPLEMENTATION_REPORT.md` | This report. |

### Modified

| File | Change |
|---|---|
| `src/FreeTeachClass.App/Views/AssignmentDetailPage.xaml` | Removed submission form, file picker trigger, link input, submit button and old fallback hyperlink; added submission-status heading, status refresh hint, "Open in Google Classroom" button, submission-location caption and missing/invalid-link InfoBar warning. |
| `src/FreeTeachClass.App/Views/AssignmentDetailPage.xaml.cs` | Removed `FileOpenPicker`, selected-file handlers, link `TextChanged` handler, submit click handler and confirmation dialog; added `OnOpenInClassroomClick` that re-checks the validated `ClassroomUri` and calls `Windows.System.Launcher.LaunchUriAsync`. |
| `src/FreeTeachClass.App/ViewModels/AssignmentDetailViewModel.cs` | Removed all direct-submission write state, commands and helper methods; kept read-only submission status loading/display; added validated Classroom link properties and localized link warnings. |
| `src/FreeTeachClass.App/ViewModels/AssignmentItemViewModel.cs` | `ClassroomUri` now uses `ClassroomLinkResolver.Resolve` instead of raw `Uri.TryCreate` validation. |
| `src/FreeTeachClass.App/ViewModels/AnnouncementItemViewModel.cs` | `ClassroomUri` now uses `ClassroomLinkResolver.Resolve` instead of raw `Uri.TryCreate` validation. |
| `src/FreeTeachClass.App/Strings/en/Resources.resw` | Added six new assignment-detail localization keys. |
| `src/FreeTeachClass.App/Strings/ru/Resources.resw` | Added the same six keys in Russian. |
| `src/FreeTeachClass.App/Strings/uk/Resources.resw` | Added the same six keys in Ukrainian. |
| `tests/FreeTeachClass.Application.Tests/AssignmentSubmissionServiceTests.cs` | Added `GetAsync` delegation, null-result and cancellation tests; extended the fake gateway to record arguments and honor cancellation. Existing write-orchestration tests untouched. |
| `tests/FreeTeachClass.Infrastructure.Tests/GoogleClassroomMapperTests.cs` | Added `AlternateLink` mapping and whitespace-to-null mapping tests. |

No changes were made to `PlanViewModel.cs`, `PlanPage.xaml`, `AnnouncementsPage.xaml`, shared submission infrastructure, OAuth scope classes, Alpha files, project configuration or dependencies.

---

## 3. Submission operations removed from Beta execution paths

Removed from the Beta assignment detail presentation/execution path:

- `FileOpenPicker`, `PickMultipleFilesAsync`, `InitializeWithWindow` and file-picker error handling in `AssignmentDetailPage.xaml.cs`.
- `OnAddFilesClick`, `OnRemoveFileClick`, `OnSubmissionLinkTextChanged` and `OnSubmitClick`.
- Submission confirmation `ContentDialog` and its `Detail_SubmitDialog*` usage.
- `SubmissionFileViewModel`, `SelectedFiles`, `SubmissionLink`, `AddFiles`, `RemoveFile`, `SubmitAsync`, `ShowSubmissionForm`, `CanSubmit`, `CanAddFiles`, `HasSelectedFiles`, `HasSubmissionInput`, `IsApiSubmissionSupported`, `ShowWebFallback`, `DescribeFailure`, `ShouldOfferWebFallback`, `FormatSize` and `MaxAttachments` from `AssignmentDetailViewModel`.
- All `SelectedFiles` collection-change subscription and write-state notifications.
- The API-only warning (`Detail_ApiOnlyNotice`) and failure-to-fallback behavior.

Beta now invokes only the read method `IAssignmentSubmissionService.GetAsync` from `AssignmentDetailViewModel` for read-only submission status. Source inspection of `src/FreeTeachClass.App` (excluding build output) found no references to `SubmitAsync`, `turnIn`, `modifyAttachments`, Drive upload/`DriveService` for submission, `FileOpenPicker`, selected-file state, or removed submit-confirmation UI. Removed controls are absent from the regenerated XAML code-behind; the only new click handler is `OnOpenInClassroomClick`.

The Beta UI no longer exposes:

- A file picker or upload control.
- Selected-file or remove-file controls.
- A link submission input.
- A Turn in / Submit button.
- A direct-submission confirmation dialog.

---

## 4. Preserved shared infrastructure

The following shared Alpha-capable infrastructure was intentionally preserved without functional deletion or weakening:

- `src/FreeTeachClass.Application/Submissions/AssignmentSubmissionService.cs` — both `GetAsync` and `SubmitAsync` remain available.
- `src/FreeTeachClass.Application/Abstractions/ISubmissionGateway.cs` — read and write methods remain.
- `src/FreeTeachClass.Infrastructure/Google/GoogleSubmissionGateway.cs` — `GetStudentSubmissionAsync`, `AddLinkAsync`, `AddFileAsync` and `TurnInAsync` remain.
- `src/FreeTeachClass.Application/Submissions/SubmissionFile.cs` and `SubmissionException.cs`.
- Domain entities `AssignmentSubmission` and `SubmissionAttachment`.
- DI registrations for `IAssignmentSubmissionService` and `ISubmissionGateway`.
- All existing `AssignmentSubmissionServiceTests` write-orchestration tests, unchanged and passing.

No Alpha workspace or Alpha branch content was accessed or modified.

---

## 5. OAuth scope findings

### Current configuration observed

`src/FreeTeachClass.Infrastructure/Google/GoogleOAuthScopes.cs` defines `CurrentVersion = 3` and requests these scopes through `GoogleOAuthScopes.All`:

- `openid`
- `https://www.googleapis.com/auth/userinfo.profile`
- `https://www.googleapis.com/auth/userinfo.email`
- `https://www.googleapis.com/auth/classroom.courses.readonly`
- `https://www.googleapis.com/auth/classroom.coursework.me.readonly`
- `https://www.googleapis.com/auth/classroom.coursework.me` — write scope
- `https://www.googleapis.com/auth/classroom.announcements.readonly`
- `https://www.googleapis.com/auth/classroom.topics.readonly`
- `https://www.googleapis.com/auth/drive.file` — write/upload scope

`GoogleAuthGateway` passes `GoogleOAuthScopes.All` to `GoogleWebAuthorizationBroker.AuthorizeAsync`, checks `AuthStateStore.IsCurrent(GoogleOAuthScopes.CurrentVersion)` during session restore, clears a stored token when the scope version is stale, and marks the current version after authorization.

### Consumer analysis in this workspace

- Read-only Beta features require the OIDC userinfo scopes plus the four `classroom.*.readonly` scopes (`courses.readonly`, `coursework.me.readonly`, `announcements.readonly`, `topics.readonly`).
- `AssignmentSubmissionService.GetAsync` delegates to `GoogleSubmissionGateway.GetStudentSubmissionAsync`, which uses the Classroom `studentSubmissions.list` read endpoint and does not require a write scope.
- `classroom.coursework.me` and `drive.file` are used only by the shared submission write flow in `GoogleSubmissionGateway` (`AddLinkAsync`, `AddFileAsync`, `TurnInAsync` and Drive upload). Beta no longer invokes any of those methods.
- No other consumer of `classroom.coursework.me` or `drive.file` was found in the repository.
- Conclusion: Beta can operate read-only without those two write scopes.

### Decision and Alpha coordination

The shared `GoogleOAuthScopes` class was **not modified** in Phase 0. It is shared infrastructure that may still be required by Alpha for its direct-submission workflow, and Alpha consumers cannot be verified from this workspace. Before changing scopes:

1. Confirm with Alpha whether Alpha still uses `SubmitAsync` / `GoogleSubmissionGateway` write methods and must keep `classroom.coursework.me` and `drive.file`.
2. Prefer an additive, Beta-specific read-only scope policy or an approved shared split, rather than blindly changing the shared scope list.
3. If the shared list is ever changed to read-only, update `GoogleOAuthScopesTests` and verify Alpha no longer expects write access.

### Re-consent impact

Any change to the requested scope set should bump `GoogleOAuthScopes.CurrentVersion`. Existing tokens were issued with the old scope set; `AuthStateStore.IsCurrent` will then report stale, `GoogleAuthGateway` will clear the stored DPAPI token, and the next launch will show the Google consent screen and require one-time sign-in. Without a version bump, existing tokens would continue to carry the old write permissions even if new requests stopped asking for them. Removing scopes does not silently downgrade a previously issued token.

---

## 6. URL validation behavior

Implemented in `ClassroomLinkResolver.Resolve(string? link)`:

- `null`, empty or whitespace-only input returns `null`.
- Leading/trailing whitespace is trimmed before parsing; this behavior is covered by tests.
- Value must parse as an absolute URI with `Uri.TryCreate(..., UriKind.Absolute, ...)`.
- Scheme must be exactly `https` (case-insensitive comparison; `http` and all non-HTTPS schemes are rejected).
- User information (embedded credentials such as `user@` or `user:pass@`) is rejected.
- Non-default explicit ports are rejected; standard HTTPS/default port is accepted.
- Host must match the exact allowlist entry `classroom.google.com` (case-insensitive). Subdomains are rejected.
- Official path, query and fragment are preserved in the returned `Uri`.
- No URL is ever constructed or fabricated when the value is missing or invalid.

Allowlist decision and evidence:

- Official Google Classroom API documentation for `courses.courseWork` was checked and states that `alternateLink` is an absolute link to the course work in the Classroom web UI and is only populated when `state` is `PUBLISHED`.
- Existing workspace data only had the mapper passing through `AlternateLink` from Google with `NullIfWhiteSpace`; no real API response sample with a non-null assignment `AlternateLink` exists in the repository.
- The allowlist therefore contains only `classroom.google.com`.
- `www.classroom.google.com` and other possible aliases are intentionally **not** accepted until observed from a real API response and explicitly approved. This decision is encoded in `ClassroomLinkResolver` and covered by an explicit test.

UI behavior:

- The "Open in Google Classroom" button is enabled only when `AssignmentItemViewModel.ClassroomUri` resolves to a valid link.
- Clicking re-reads the validated `ClassroomUri`; if valid it calls `Windows.System.Launcher.LaunchUriAsync` to open the system default browser. If null, no launch occurs.
- If the assignment has no `AlternateLink`, the localized `Detail_LinkMissing` warning is shown.
- If an `AlternateLink` exists but fails validation, the localized `Detail_LinkInvalid` warning is shown.
- The same resolver is used by `AssignmentItemViewModel`, `AnnouncementItemViewModel`, and `PlanViewModel` (through the assignment item factory), so unrelated hosts or non-HTTPS links are not exposed as clickable Classroom links elsewhere in the Beta UI.

---

## 7. Tests executed and exact results

### Application tests

Command:

```text
dotnet test tests/FreeTeachClass.Application.Tests/FreeTeachClass.Application.Tests.csproj -c Release --nologo
```

Exact result:

```text
Passed!  - Failed:     0, Passed:   112, Skipped:     0, Total:   112, Duration: 289 ms - FreeTeachClass.Application.Tests.dll (net10.0)
```

Changes covered: 81 existing tests preserved; 31 new test cases added:

- `ClassroomLinkResolverTests`: 28 cases covering valid official HTTPS links, path/query/fragment preservation, missing/empty/whitespace/relative/malformed values, non-HTTPS and unsafe schemes, unrelated hosts, subdomain/credential/port rejection, and explicit `www.classroom.google.com` rejection.
- `AssignmentSubmissionServiceTests`: 3 new `GetAsync` read-path tests (delegation and return value, null submission, cancellation propagation). Existing submission write tests remain present and passing.

### Infrastructure tests

Command:

```text
dotnet test tests/FreeTeachClass.Infrastructure.Tests/FreeTeachClass.Infrastructure.Tests.csproj -c Release --nologo
```

Exact result:

```text
Passed!  - Failed:     0, Passed:    47, Skipped:     0, Total:    47, Duration: 1 s - FreeTeachClass.Infrastructure.Tests.dll (net10.0)
```

Changes covered: 43 existing tests preserved; 4 new test cases added:

- `GoogleClassroomMapperTests`: 2 new `AlternateLink` mapping tests.
- `GoogleOAuthScopesTests`: 2 new read-scope presence/no-duplicate invariant tests.

### Combined total

**159 passed, 0 failed, 0 skipped** across the two test projects.

### Additional verification checks

- Localization resource check: `Strings/en/Resources.resw`, `Strings/ru/Resources.resw`, `Strings/uk/Resources.resw` each contain **251 keys**, no duplicate keys, and identical key sets across all three languages (the 6 new keys are present in all three).
- Source inspection of `src/FreeTeachClass.App` (excluding build output) confirmed no references to `SubmitAsync`, `turnIn`, `modifyAttachments`, submission Drive upload/`DriveService`, `FileOpenPicker`, removed submission controls or removed ViewModel submission properties.
- This phase did **not** perform live Google Classroom verification with a real Google account, and did **not** run a UI automation test suite (App is `net8.0-windows`; existing test projects target `net10.0` and cannot reference App directly).

---

## 8. Build results

Command:

```text
dotnet build src/FreeTeachClass.App/FreeTeachClass.App.csproj -c Release -p:Platform=x64 --no-incremental --nologo
```

Exact result:

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:01:05.70
```

- Build output: `src\FreeTeachClass.App\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\FreeTeachClass.App.dll`.
- Regenerated XAML for `AssignmentDetailPage` contains the new localized keys, missing/invalid-link warning binding, and `OnOpenInClassroomClick` handler; removed submission bindings and handlers are absent from the generated output.
- No MSIX packaging or publish command was run in Phase 0.

---

## 9. Known limitations

- **No live Google account verification was performed.** Actual `AlternateLink` values returned by Google for real assignments were not observed in this workspace. Only `classroom.google.com` is allowlisted; if Google returns another official host such as `www.classroom.google.com`, the link will currently be treated as invalid until verified and the allowlist is updated in one place.
- **No runtime UI verification was performed.** The app was built successfully, but the assignment detail page was not launched interactively in this session. Browser launch behavior of `Windows.System.Launcher.LaunchUriAsync`, keyboard flow, and localized rendering in en/ru/uk still require manual verification.
- **Browser launch failure is not surfaced.** `Launcher.LaunchUriAsync` returns a success flag that is currently not displayed to the user; if the OS cannot launch a browser, no error message is shown and no submission success state is claimed.
- **OAuth write scopes are still requested by Beta.** Because shared `GoogleOAuthScopes.All` was not changed, Beta still asks Google for `classroom.coursework.me` and `drive.file` at consent/sign-in even though Beta no longer calls write methods. This is a least-privilege follow-up requiring Alpha coordination.
- **Obsolete submission resource keys remain.** Keys such as `Detail_SelectedFiles`, `Detail_AttachFiles`, `Detail_LinkOptional`, `Detail_Submit`, `Detail_SubmitDialog*`, `Detail_ApiOnlyNotice`, submission error strings and size-format keys remain in all three resource files for Alpha compatibility/cleanup later; they are no longer referenced by the Beta UI source. Key parity was preserved.
- **Announcement/assignment link validation is stricter than before.** Any non-HTTPS or non-`classroom.google.com` `AlternateLink` on announcements or assignments will now be treated as unavailable; this was not verified against live Google data.
- **App ViewModel behavior lacks automated test coverage** due to the existing target-framework boundary; logic was placed in Application where practical (`ClassroomLinkResolver`, read delegation), and UI removal was verified by source/build inspection.
- **Phase 0 did not include unrelated stabilization items** such as the missing `PlanPage` `OpenCommand` binding, Dashboard stub cards, theme startup restore, AI localization, packaging/branding/CI, or the Spruce design system.

---

## 10. Remaining issues

1. **Live verification with a real Google account** before release:
   - Confirm the actual host and path shape of assignment `AlternateLink` responses and update the allowlist only if a documented official host is observed.
   - Verify read-only submission status states (turned in, late, returned, returned for revision, not turned in, no submission) and existing attachments display correctly.
   - Confirm no `turnIn`, `modifyAttachments` or Drive upload network calls occur in Beta.
   - Confirm missing/invalid link warnings appear and no browser launches, and that valid links open the default browser to the official assignment page.
   - Confirm en/ru/uk text rendering and keyboard/accessibility behavior on the updated assignment detail card.
2. **OAuth read-only policy follow-up** after Alpha coordination:
   - Decide whether to add a Beta-specific read-only scope policy at the composition layer or split shared scope policy with approval.
   - Bump `GoogleOAuthScopes.CurrentVersion` or equivalent policy version to invalidate old tokens and trigger one-time re-consent.
   - Update/add scope policy tests once the change is approved.
3. **Manual UI and localization verification** of the new button, hints and warnings at runtime; no UI automation coverage currently exists.
4. **Cleanup of obsolete Beta submission resource keys** after confirming Alpha resource compatibility; they remain untouched in this phase.
5. **Unrelated remaining audit/stabilization items remain open and out of Phase 0 scope** (e.g., Plan `OpenCommand` binding, Dashboard placeholder cards, theme restore, AI localization, packaging/branding/CI, Spruce design-system implementation). Phase 1 has not been started.
