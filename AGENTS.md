# FREETEACHCLASS

## Project Manifest — Beta v1.0

**Product name:** FreeTeachClass  
**Branch:** `beta`  
**Product type:** Demonstration / Future Public Release  
**Development foundation:** FreeTeachClass / Classroom Assistant shared codebase  
**Platform:** Windows  
**UI Framework:** WinUI 3  
**Primary integration:** Google Classroom API  
**Development approach:** Design-focused, functionality-preserving  
**Status:** Active Development

---

## 1. Project Vision

FreeTeachClass Beta is the redesigned, demonstration-oriented evolution of the original FreeTeachClass application.

Its purpose is to present Google Classroom functionality through a modern, polished and recognizable interface inspired by the design philosophies of Notion, Discord and Steam.

The application should be suitable for demonstrating to other people and eventually becoming the public release of FreeTeachClass.

Beta is not a disposable prototype. It is a real application whose functionality must continue to work while its visual identity and user experience evolve.

The project must preserve the existing functional foundation instead of starting from scratch.

## 2. Relationship with Alpha

The project has two long-term development branches:

| Branch | Product | Main purpose |
|---|---|---|
| `alpha` | Classroom Assistant | Stability, functionality and development |
| `beta` | FreeTeachClass | Modern interface, presentation and future public release |

### Alpha — Classroom Assistant

- Preserves the established FreeTeachClass interface.
- Prioritizes reliability and functional improvements.
- Serves as the primary development and testing environment for new functionality.
- Provides a foundation for future integrations and features.

### Beta — FreeTeachClass

- Introduces a substantially redesigned interface.
- Prioritizes presentation, usability and visual consistency.
- Preserves useful functionality from the existing application.
- Receives suitable improvements from Alpha after they have been evaluated.
- Becomes the future public-facing FreeTeachClass release.

The two branches must not be treated as unrelated applications.

Shared functionality should remain reusable wherever practical.

Do not merge branches blindly. Review changes for compatibility before integrating them.

## 3. Core Development Philosophy

1. Do not rewrite the application from scratch.
2. Preserve working functionality.
3. Prioritize a polished and consistent user experience.
4. Keep business logic separate from presentation.
5. Reuse existing services, models and infrastructure.
6. Avoid unnecessary architectural changes.
7. Do not introduce visual changes that silently break existing features.
8. Make changes incrementally and verify them.
9. Document known limitations honestly.
10. Keep the application suitable for real demonstrations.

## 4. Visual Identity and UI Direction

The Beta interface should be inspired by the following products:

- Notion — clean layouts, information hierarchy, workspace organization and restrained visual design.
- Discord — navigation structure, communities/courses organization, panels and interaction patterns.
- Steam — polished application presentation, visual hierarchy, content discovery and product-like experience.

These are design references, not templates to copy.

FreeTeachClass must develop its own visual identity.

### Design principles

- Modern Windows application experience.
- Consistent typography and spacing.
- Clear navigation hierarchy.
- Reusable UI components.
- Thoughtful use of colors, surfaces and visual states.
- Responsive layouts where appropriate.
- Accessible controls and readable content.
- Smooth and predictable interactions.
- Consistent light and dark themes where supported.

The redesign must be systematic. Avoid isolated visual modifications that create inconsistent pages.

## 5. Technical Foundation

The existing technology stack and architecture must be inspected before making changes.

Known project technologies include:

- C# / .NET.
- WinUI 3.
- Google Classroom API.
- OAuth authentication.
- Existing application and infrastructure layers.
- Existing AI provider integrations.

Do not assume that every technology or component is configured identically in every branch.

Preserve the existing architectural boundaries.

The preferred separation is:

- Domain and models.
- Application logic.
- Infrastructure and integrations.
- Presentation and UI.
- AI integrations.

Do not move or duplicate entire layers without a documented architectural reason and explicit approval.

## 6. Google Classroom Integration

Google Classroom API remains the primary integration mechanism.

Existing working functionality should be preserved, including:

- Google authentication.
- Course retrieval.
- Course navigation.
- Assignment browsing.
- Course materials.
- Student submission status viewing.
- Supported Classroom data operations.

Do not assume that every Google Classroom operation is available to every application or OAuth project.

Known limitations must be documented and reflected accurately in the interface.

### 6.1 Assignment Submission Policy

Direct assignment submission is disabled in Beta.

The application must not attempt to submit assignments through `turnIn` or other submission-write operations in this branch.

When a user selects the submission action:

1. Open the corresponding assignment in the official Google Classroom website.
2. Prefer the official `alternateLink` returned by Google Classroom when available.
3. If a valid link is unavailable, show an understandable error or fallback message.
4. Do not fabricate URLs.
5. Do not display a false success state.
6. Do not imply that the assignment was submitted by FreeTeachClass.

The interface should communicate that submission takes place in Google Classroom.

This restriction is specific to Beta's product behavior.

Do not delete shared submission-related models, services or infrastructure merely because the Beta interface does not use them.

The limitation may be reconsidered only after a supported and verified solution has been established.

## 7. Artificial Intelligence

Existing AI functionality should be preserved where it works.

The application may include:

- Built-in AI Assistant.
- Contextual assistance.
- Assignment and course analysis.
- Supported AI provider integrations.
- Future external AI agent integrations.

AI features must not compromise the stability of core Classroom functionality.

AI-generated actions must respect user authorization and application permissions.

Do not invent provider capabilities or claim an integration works without verification.

## 8. Feature Development Strategy

Beta development follows these priorities:

### P0 — Product Foundation

- Stable application startup.
- Authentication and account connection.
- Course retrieval.
- Assignment browsing.
- Materials and submission status viewing.
- Reliable navigation.
- Consistent redesigned UI.
- Clear error handling.
- External Google Classroom assignment navigation instead of direct submission.
- Reproducible build.

### P1 — Experience and Productivity

- Modern dashboard.
- Improved course and assignment organization.
- Search and filtering.
- UI polish and accessibility.
- Caching and synchronization improvements.
- Notifications where supported.
- Improved loading and empty states.

### P2 — Advanced Experience

- AI Assistant presentation and improvements.
- AI streaming where supported.
- External AI agent integrations.
- Calendar synchronization.
- Additional productivity tools.
- Advanced personalization.

A visually impressive feature must not take priority over broken core functionality.

## 9. AI Coding Agent Rules

AI agents are implementation assistants.

Before changing anything, they must:

- Read this entire `AGENTS.md`.
- Inspect the repository structure.
- Understand the current architecture.
- Identify existing reusable components.
- Check the corresponding Alpha/Beta responsibilities.
- Understand the impact of proposed changes.

Agents must:

- Avoid unnecessary rewrites.
- Preserve existing behavior.
- Prefer small, reviewable changes.
- Explain significant architectural decisions.
- Avoid replacing working components without justification.
- Run relevant tests after changes.
- Report build and test results accurately.
- Document unresolved problems.

Agents must never claim a feature, build or test works without verification.

## 10. UI Development Rules

The new Beta interface is a major product objective.

However:

- Do not redesign the entire application in one uncontrolled operation.
- Do not create inconsistent page-specific design systems.
- Do not duplicate business logic inside UI components.
- Do not introduce placeholder controls that appear functional.
- Do not remove working functionality without explicit approval.
- Do not use invented or misleading data in production UI.

Create and maintain reusable components and shared visual conventions.

Before implementing a major redesign, document the proposed navigation, page structure and design system.

## 11. Quality Assurance

Every significant change must have an appropriate verification strategy.

The project should maintain:

- Unit tests.
- Integration tests where practical.
- Regression tests.
- Build verification.
- UI verification.
- Authentication and API error handling tests.
- Release and packaging verification.

The existing test suite must be preserved.

Do not weaken or delete tests merely to make a build pass.

A successful compilation alone does not prove that a feature works.

## 12. Release Strategy

Beta is intended to become the public FreeTeachClass release.

Before public release, the application must have:

- Consistent visual identity.
- Reliable core functionality.
- Stable authentication.
- Functional course and assignment browsing.
- Correct external assignment navigation.
- Clear limitation messaging.
- Reliable error handling.
- Verified builds and packaging.
- Updated documentation.

Do not label an unstable development build as a stable release.

## 13. Branch Management Rules

The active branch for this manifest is `beta`.

Before making changes:

1. Verify the current Git branch.
2. Confirm that the branch is `beta`.
3. Do not switch branches automatically.
4. Do not commit or push without authorization.
5. Do not modify `alpha`.
6. Do not merge changes automatically.
7. Preserve the ability to compare and review branch differences.

Shared changes must be evaluated for compatibility with both branches.

## 14. Documentation Requirements

Keep documentation accurate and updated.

Important documentation includes:

- Project architecture.
- UI design system.
- Feature inventory.
- Google Classroom API limitations.
- Authentication and security.
- Build and test instructions.
- Release process.
- Known issues.

Do not leave outdated documentation that contradicts actual application behavior.

## 15. Security Rules

- Never expose OAuth tokens or secrets.
- Never commit credentials.
- Preserve secure authentication practices.
- Respect Google API permissions and restrictions.
- Do not bypass access controls.
- Validate external links before opening them.
- Do not send private Classroom data to external AI providers without appropriate user authorization.

## 16. First Development Mission

The first mission is Beta Branch Reconnaissance and Redesign Planning.

Before implementing the new interface:

1. Inspect the current Beta branch.
2. Read existing project documentation and `docs/PROJECT_AUDIT.md`.
3. Identify the current UI structure and reusable components.
4. Identify working features that must be preserved.
5. Review the existing design and navigation.
6. Propose a new visual design direction inspired by Notion, Discord and Steam.
7. Define the navigation structure and page hierarchy.
8. Identify the components that need redesign.
9. Document how the submission action will redirect to Google Classroom.
10. Prepare an incremental implementation roadmap.

The first mission must not modify application source code or project configuration.

Create `docs/BETA_REDESIGN_PLAN.md` containing the findings and proposed plan.

Wait for explicit approval before implementing the redesign.

---

**FREETEACHCLASS — ONE FOUNDATION. TWO DEVELOPMENT PATHS. ONE PUBLIC-FACING PRODUCT.**