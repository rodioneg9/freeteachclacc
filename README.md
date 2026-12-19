# FreeTeachClass

English | [Русский](README.ru.md)

---

# FreeTeachClass — unofficial desktop client for Google Classroom

**Status:** Under active development (Beta)  
**Platform:** Windows (WinUI 3, .NET 8)  
**Primary integration:** Google Classroom API  
**Product type:** Demonstration / future public release  

FreeTeachClass Beta is the redesigned, demonstration-oriented evolution of the original FreeTeachClass application (internally codenamed "Classroom Assistant"). Its purpose is to present Google Classroom functionality through a modern, polished interface inspired by Notion, Discord, and Steam.

**Beta is not a disposable prototype.** It is a real application whose functionality must continue to work while its visual identity and user experience evolve.

> ⚠️ **Important:** This project is not affiliated with, sponsored by, or endorsed by Google LLC. Google Classroom and Google are trademarks of Google LLC. Use the official Google Classroom website for operations not supported by this client.

---

## Table of contents

1. [Project vision](#project-vision)
2. [Important development disclosure](#important-development-disclosure)
3. [Known issues and limitations](#known-issues-and-limitations)
   - [Assignment submission](#assignment-submission)
   - [Layout and fullscreen issues](#layout-and-fullscreen-issues)
   - [Large assignment collections](#large-assignment-collections)
   - [Incomplete functionality](#incomplete-functionality)
   - [Google Classroom API limitations](#google-classroom-api-limitations)
   - [FAQ about assignment submission](#faq-about-assignment-submission)
   - [Technical note for developers: Google Classroom turnIn restrictions](#technical-note-for-developers-google-classroom-turnin-restrictions)
4. [Features](#features)
5. [Technology stack](#technology-stack)
6. [Installation and requirements](#installation-and-requirements)
7. [Architecture](#architecture)
8. [Project status](#project-status)
9. [Disclaimer](#disclaimer)

---

## Project vision

FreeTeachClass Beta provides a modern desktop workspace for students to see what their Google Classroom contains and what needs attention.

**Core design principles:**
- **Calm:** Deep, low-glare dark surfaces by default; restrained accent color; border-led cards instead of heavy shadows; generous but disciplined spacing.
- **Clear:** One page goal per screen; strong typographic hierarchy; grouped navigation with plain labels; status shown with text and icon, not color alone.
- **Trustworthy:** Real data only; no decorative fake widgets, placeholder "coming soon" cards or invented success states. External actions are labeled honestly.
- **Scholarly / editorial:** Notion-like workspace structure and readable content blocks; metadata presented as quiet rows; descriptions and materials treated as first-class reading surfaces.

**Visual language (codename: Spruce):**
- Dark theme by default (`#0E1412` canvas), with full Light and System alternatives
- Sea-glass accent (`#6AD4B8` dark / `#176C5C` light) reserved for primary actions, focus/selection, and key links
- Localized interface: English, Russian, Ukrainian

---

## Important development disclosure

**FreeTeachClass was developed with substantial assistance from AI coding tools.**

AI-assisted development has resulted in areas of inconsistent implementation, incomplete functionality, technical debt, and bugs. The project is actively being tested, corrected, and improved. This admission does not mean the application is unusable — it means the codebase is honest about its current engineering limitations and is actively working toward stability.

Do not claim that AI development automatically makes the project unreliable; equally, do not claim that it is fully production-ready. The application is suitable for demonstration and active development, but not yet for public release.

---

## Known issues and limitations

### Assignment submission

Direct assignment submission through the application is currently disabled.

Users cannot submit assignments directly through FreeTeachClass Beta. The `turnIn` workflow is not available in the Beta interface. Users should open the corresponding assignment in the official Google Classroom website to perform submission-related actions.

#### Why can't I submit assignments directly?

FreeTeachClass Beta does not submit assignments directly through Google's `courses.courseWork.studentSubmissions.turnIn` API method. This is not a missing button or an ordinary bug — it is an API permission restriction imposed by Google.

Google's official documentation for the `turnIn` method specifies two requirements:

1. The request must be made by the student who owns the specified `StudentSubmission`.
2. The request must be made by the Developer Console project that created the corresponding `CourseWork` item (or applicable add-on attachment).

Having the required OAuth scope (`https://www.googleapis.com/auth/classroom.coursework.me`) is **not sufficient** by itself. The scope grants the relevant authorization category, but it does not override the Developer Project ownership restriction. If an assignment was created by a different Developer Console project, a third-party application generally cannot use its own OAuth client to turn in that student's submission. Google may respond with `PERMISSION_DENIED`.

FreeTeachClass is an independent third-party client. Its OAuth application cannot be assumed to be the same Developer Console project that created assignments in users' Google Classroom courses. Consequently:

- The required OAuth scope alone is insufficient.
- Requesting additional OAuth scopes does not remove the Developer Project ownership restriction.
- Re-authenticating the user does not change which Developer Project created the original assignment.
- Implementing more code around `turnIn` cannot bypass Google's server-side permission checks.
- The application cannot guarantee that direct submission will work across arbitrary existing Classroom courses and assignments.

Implementing a universal "Submit" button would create a misleading user experience: the button could appear available while the API rejects the actual request. For this reason, direct submission is intentionally disabled in FreeTeachClass Beta.

This is an API permission limitation, not simply an unfinished button or an ordinary application bug.

#### What users can do instead

Open the relevant assignment in the official Google Classroom website and submit your work there. FreeTeachClass can still display available assignment information and read-only submission status where supported, but it does not upload or submit files on your behalf.

#### FAQ about assignment submission

**Where is the Submit or Turn In button?**

Direct submission is intentionally unavailable in the Beta version because the required API operation is restricted for this project. Open the assignment in the official Google Classroom website to submit your work.

**Why doesn't FreeTeachClass submit assignments directly?**

The relevant Google Classroom API operation encountered `ProjectPermissionDenied`. This is not a UI problem that can be fixed by simply adding a button.

**Can this be fixed by adding more code?**

Not by itself. The underlying API permission restriction must be resolved first. Reimplementing the same API request does not grant additional permissions.

**Can I still see my submission status?**

Yes, read-only submission information is available where supported by the API.

**Will direct submission be added later?**

Do not promise this. Explain that it depends on whether the underlying Google API access limitation can be legitimately resolved.

---

#### Technical note for developers: Google Classroom turnIn restrictions

This section is useful to developers of other independent Google Classroom integrations who encounter the same problem.

**The API method**

`courses.courseWork.studentSubmissions.turnIn` is used to turn in student work. Google's official documentation specifies that the request can only be made by the student who owns the specified `StudentSubmission`, and by the Developer Console project that created the corresponding `CourseWork` item (or applicable add-on attachment).

Official documentation: https://developers.google.com/workspace/classroom/reference/rest/v1/courses.courseWork.studentSubmissions/turnIn  
Additional guide: https://developers.google.com/workspace/classroom/guides/manage-coursework

**OAuth scopes vs. Developer Project ownership**

The required OAuth scope is `https://www.googleapis.com/auth/classroom.coursework.me`. However, having this scope does **not** guarantee permission to turn in arbitrary assignments. The scope grants the relevant authorization category, but it does not override the Developer Project ownership restriction.

`ProjectPermissionDenied` should be investigated as a project-level API permission/access restriction rather than automatically treated as an ordinary coding error.

**Adding scopes, rewriting HTTP requests, changing UI code, or introducing another API wrapper does not necessarily resolve project-level restrictions.**

Before implementing a complete submission workflow, developers should verify that their own Google Cloud project and intended API use case are actually permitted to invoke the operation. They should test the required operation in their own authorized environment before investing substantial time in UI and upload infrastructure. They should consult current official Google Classroom API documentation and Google's applicable access requirements. They must not attempt to bypass Google's access controls.

**When turnIn may legitimately work**

`turnIn` may legitimately work when the calling application's Developer Console project is the same project that created the corresponding `CourseWork` item. Another project may have different access permissions and must verify its own situation. This restriction is specific to FreeTeachClass's context as an independent third-party client; do not claim that `turnIn` is universally unavailable for every Google Classroom API project.

**Recommended user experience**

Redirect users to the official Classroom assignment page rather than fabricating a submission UI that may fail with `PERMISSION_DENIED`.




### Layout and fullscreen issues

The Assignments page may have layout problems in maximized or fullscreen window modes. Assignment cards and their contents may shift horizontally or become incorrectly aligned.

### Large assignment collections

The application may have performance and usability issues when displaying large collections of assignments. Users with many assignments may experience slower loading or visual layout problems. No exact performance measurements are available.

### Incomplete functionality

Some features may be incomplete, unstable, or not fully tested. The project distinguishes between:
- **Implemented features** — working, covered by automated tests
- **Partially implemented features** — logic verified, UI/runtime verification incomplete
- **Known limitations** — documented issues described in this section
- **Planned features** — not yet implemented (e.g., global search, notifications, calendar synchronization, course detail pages)

Do not treat planned functionality as currently available.

### Google Classroom API limitations

Some operations depend on Google Classroom API permissions and access restrictions. Not all Google Classroom operations are available to every application or OAuth project. Do not expect this client to perform every action available in the official Google Classroom website.

---

## Features

The following features are implemented in FreeTeachClass Beta:

| Feature | Status | Notes |
|---------|--------|-------|
| Google Account authentication (OAuth 2.0 / PKCE) | Implemented | System browser + loopback redirect; tokens stored with Windows DPAPI |
| Dashboard | Implemented | Greeting, course count, active assignments, nearest deadline, "Today" list, refresh |
| Courses | Implemented | Read-only list; course name, section/room, assignment count; not clickable (no course detail page yet) |
| Assignments | Implemented | List with title, course, topic, description preview, materials, due text, status badge; course × topic × status filters; due date / publication sort |
| Assignment details | Implemented | Title, course, due date, work type, max points, description, materials, read-only submission status, grade; "Open in Google Classroom" button |
| Announcements | Implemented | Feed with author, publication date, linkified text, materials, per-course filter |
| Learning Plan | Implemented | Merged chronological timeline of confirmed lessons and published assignments; "Details" button on assignments; validated "Open in Classroom" link |
| Upcoming lessons | Implemented | Lesson detection from announcements; draft/confirmed/dismissed status; subject/date/time/URL editing |
| AI Assistant | Implemented | In-memory chat; quick prompts (Explain / Plan / Check); assignment context attachment; provider/model/custom base URL configuration; API key management with DPAPI |
| Theme customization | Implemented | System / Light / Dark; saved preference restored on startup; live switching without restart |
| Local settings and caching | Implemented | Local JSON cache; AI settings; preferences file; DPAPI-encrypted OAuth tokens and AI keys |

**Direct assignment submission is disabled.** The application never calls `turnIn` or other submission-write operations. It only opens the validated official Google Classroom web page in the system browser.

---

## Technology stack

| Layer | Technology | Version |
|-------|-----------|---------|
| Language | C# | .NET 8 |
| UI framework | WinUI 3 | Windows App SDK 2.5.1 |
| Target framework (App) | `net8.0-windows10.0.19041.0` | Windows 10 19041+ |
| Target framework (libraries) | `net8.0` | .NET 8.0 |
| Target framework (tests) | `net10.0` | .NET 10.0 |
| Primary integration | Google Classroom API | OAuth 2.0 / PKCE |
| Local storage | JSON cache, Windows DPAPI | OAuth tokens, AI keys, UI preferences |
| Test framework | xUnit | .NET 10.0 |
| MVVM | CommunityToolkit.Mvvm | 8.4.2 |

**Four-layer architecture:**

1. **Domain** (`FreeTeachClass.Domain`) — entities, enums, abstractions
2. **Application** (`FreeTeachClass.Application`) — application logic, AI services, submission orchestration, localization bridge
3. **Infrastructure** (`FreeTeachClass.Infrastructure`) — Google API clients, OAuth gateway, DPAPI storage, JSON cache, AI provider adapters
4. **Presentation** (`FreeTeachClass.App`) — WinUI 3 pages, view models, services, Spruce design system

---

## Installation and requirements

### Supported platform

Windows 10 version 17763.0 (Windows 10, October 2018 Update) or later. x64 architecture.

### Runtime requirements

The application is self-contained and includes the .NET runtime and Windows App SDK, so it can run as a normal Windows program without a separate .NET installation.

### Installation

There is **no public release, installer, or MSIX package yet.** The application can be built from source:

```bash
# Restore dependencies
dotnet restore FreeTeachClass.slnx

# Build all projects (Release)
dotnet build FreeTeachClass.slnx --configuration Release

# Run the WinUI app (Release, x64)
dotnet run --project src/FreeTeachClass.App/FreeTeachClass.App.csproj --configuration Release
```

The compiled application is located at:
`src/FreeTeachClass.App/bin/x64/Release/net8.0-windows10.0.19041.0/win-x64/FreeTeachClass.App.exe`

### Google OAuth configuration

First-time setup requires Google OAuth client credentials. The application looks for credentials in the following order:
1. Environment variable (`GoogleOAuthOptions.ClientIdEnvironmentVariable`)
2. Configuration file: `%LOCALAPPDATA%\FreeTeachClass\oauth-client.json`
3. Built-in defaults defined in `GoogleOAuthDefaults` (`src/FreeTeachClass.Infrastructure/Google`)

If no credentials are configured, the welcome screen shows a hint explaining how to set them up.

---

## Project status

FreeTeachClass Beta is **under active development** and is **not production-ready.**

- ✅ Core classroom data browsing (courses, assignments, announcements, lessons, plan)
- ✅ Read-only submission status
- ✅ AI assistant with provider configuration
- ✅ Theme customization (System / Light / Dark)
- ❌ Direct assignment submission (disabled by Beta policy)
- ⚠️ Layout issues in maximized/fullscreen modes
- ⚠️ Performance with large assignment collections
- ⚠️ Some UI inconsistencies remain

Bugs and UI inconsistencies are still being resolved. Contributions, bug reports, and feedback are welcome.

---

## Disclaimer

FreeTeachClass is an independent, unofficial project. It is not a Google product.

**Google Classroom** and **Google** are trademarks of Google LLC. FreeTeachClass is not affiliated with, sponsored by, or endorsed by Google LLC.

Users should use the official Google Classroom website for operations not supported by this client, including assignment submission.

---
