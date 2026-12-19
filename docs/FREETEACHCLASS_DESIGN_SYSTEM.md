# FreeTeachClass Beta — Design System

**Date:** 2026-12-16  
**Product:** FreeTeachClass (Beta)  
**Internal Alpha codename:** Classroom Assistant  
**Design language codename (proposed):** **Spruce** — a calm, dark-first academic workspace  
**Status:** Design direction and specification only — **not implemented**  
**Repository change in this mission:** creation of this document only

> **Purpose and constraints.** This document defines the new original visual identity and reusable design system for FreeTeachClass Beta. It is intended to guide an incremental WinUI 3 implementation after the functional stabilization work described in `docs/FEATURE_STABILITY_AUDIT.md`. It preserves the WinUI 3 framework, the four-layer architecture, the existing services and navigation keys, the en/ru/uk localization model, and adds no UI technology or dependencies. Nothing here changes the current interface until explicitly approved and implemented page by page. All colors, sizes and components are **proposals**.

---

## 1. Product Visual Identity

### 1.1 Brand position

- **Public product:** **FreeTeachClass** — a focused, trustworthy workspace for students to see what their Google Classroom contains and what needs attention.
- **Internal Alpha codename:** Classroom Assistant — not the Beta product identity; packaging and in-app strings that expose "Classroom Assistant" must be cleaned up in release readiness.
- **Design language name:** **Spruce** (internal working name for the design system; the user-facing name remains FreeTeachClass).
- **Product feeling:** a composed study desk at dusk, not a noisy social app or generic admin dashboard. Calm surfaces, clear hierarchy, crisp typography, a sea-glass accent used sparingly, and honest states — especially about what happens outside the app (for example, assignment submission happens on the Google Classroom website).

### 1.2 Brand attributes

| Attribute | Expression in the interface |
|---|---|
| **Calm** | Deep, low-glare dark surfaces by default; restrained accent color; border-led cards instead of heavy shadows; generous but disciplined spacing. |
| **Clear** | One page goal per screen; strong typographic hierarchy; grouped navigation with plain labels; status shown with text and icon, not color alone. |
| **Trustworthy** | Real data only; no decorative fake widgets, placeholder "coming soon" cards or invented success states. External actions are labeled honestly. |
| **Scholarly / editorial** | Notion-like workspace structure and readable content blocks; metadata presented as quiet rows; descriptions and materials treated as first-class reading surfaces. |
| **Product-like** | Steam-like care for cards, hierarchy and state transitions; clear selected states and confident empty/loading/error moments without clutter. |

### 1.3 Design references — what we take and what we do not copy

| Reference | What inspires FreeTeachClass | Not copied |
|---|---|---|
| **Notion** | Workspace structure, grouping and hierarchy, quiet surfaces, readable content blocks, property-like metadata rows, restrained use of color | Monochrome-only aesthetic, exact typography/layout, emoji/icon conventions, page-cover styling |
| **Discord** | Persistent left rail, visibly grouped navigation sections, strong selected-state indicator, compact icon+label rows, footer identity/settings area, clear chat interaction model | Blurple palette, exact sidebar layout, dense gaming-style typography, badges/noise patterns |
| **Steam** | Product-like presentation of content, polished cards with subtle identity accents, clear hierarchy between overview and details, confident state design | Steam navy/blue palette, storefront/chrome layout, promotional gradients, dense desktop-store density |

**Originality rule:** FreeTeachClass uses its own **deep spruce / sea-glass / warm off-white** palette, its own course glyph accent system, its own component anatomy, and its own honest external-action patterns. No logos, icons, illustrations, layouts or copy are copied from the reference products.

### 1.4 Signature motifs

1. **Spruce surfaces:** deep green-charcoal canvas and layered tonal panels (`SurfaceCanvas` → `SurfaceBase` → `SurfaceMuted` → `SurfaceRaised`), with quiet 1px borders.
2. **Sea-glass signal:** a single teal-green accent (`#6AD4B8` dark / `#176C5C` light) reserved for primary actions, focus/selection and key links — never sprayed across every surface.
3. **Selected rail:** selected navigation item = `AccentSubtle` rounded pill + 3px leading accent bar + semibold label + accent icon.
4. **Course glyph identity:** a small rounded glyph tile with 1–2 course initials and a deterministic muted accent hue derived from the course ID, paired with the course name everywhere. Color never carries status or meaning alone.
5. **Editorial metadata rows:** small caption text with icons, hidden separators and generous wrapping — used for due dates, work type, points, course, materials and status.
6. **Honest external handoff:** primary assignment action is **Open in Google Classroom** with a persistent caption that submission happens on the Google Classroom website; missing or invalid links produce a clear inline explanation, never a fabricated URL or success state.

### 1.5 Brand voice and copy principles

- Concise, supportive, plain language; prefer "you" and concrete verbs ("Open in Google Classroom", "Sync now", "Try again").
- State limitations plainly instead of implying capability: "Work is turned in on Google Classroom." / "This assignment doesn't include a Google Classroom link. Open Google Classroom to submit your work." / "Conversation is kept only until you close the app." (only if that remains the behavior).
- No fake progress language ("Submitted!" / "Synced with Google Classroom" before confirmation) and no placeholder claims ("Coming soon") for features that do not exist.
- All user-visible text goes into `Strings/{en,ru,uk}/Resources.resw` with matching keys; AI prompts/messages that reach the user must follow the chosen UI language (see audit K3/J4).

### 1.6 Logo, app icon and illustration direction (proposal only)

- **Mark concept:** an original geometric mark — two open-page planes forming an upward chevron / leaf, optionally enclosed by a rounded square in `AccentPrimary`. It should read at 16px taskbar/tray size and 256px store size.
- **Wordmark:** "FreeTeachClass" in Segoe UI Variable Display SemiBold, tight tracking; "FreeTeachClass" is written as one word with camel-case.
- **Current state:** repository assets are 1×1 transparent placeholders and packaging says "Classroom Assistant". Do not treat current icons as the brand; asset creation and packaging rename happen in the release-readiness phase with approval.
- **Illustration/empty states:** use simple geometric glyph compositions built from the mark/line style or built-in WinUI symbols — no stock art, no new asset pipeline dependency.

### 1.7 Iconography

- Prefer built-in Windows/WinUI **Symbol** glyphs or Segoe Fluent Icons available with WinUI 3; do not add an icon package dependency without explicit approval.
- Sizes: **16px** inline/metadata, **20px** navigation and primary controls, **24px** empty-state/hero accents.
- Consistent optical weight; icons are decorative next to visible text, and always carry `AutomationProperties.Name` when icon-only.
- Status always pairs icon + text token; never rely on icon/color alone.

### 1.8 Motion principles

- Purposeful and brief: hover/pressed 100–150ms, page entrance 150–200ms, dialog/flyout 180–220ms, ease-out curves.
- No parallax, autoplay, looping decorative motion or bouncing; continuous animation is reserved for indeterminate progress.
- Honor Windows reduced-motion settings; when disabled, replace entrance/skeleton shimmer with static opacity or plain progress indicators.

---

## 2. Color Palette

### 2.1 Token architecture

- All page/component colors use **semantic tokens**, never raw hex values in page XAML.
- Tokens live in `ThemeDictionaries` (`Light`, `Dark`, and later `HighContrast`) in the App layer (e.g., planned theme resource dictionary files; existing `App.xaml` remains the starting point).
- Keep the existing brush names as **legacy aliases** during migration so current pages never break:
  - `CardBackgroundBrush` → `SurfaceBase`
  - `CardBorderBrush` → `BorderSubtle`
  - `SubtleTextBrush` → `TextTertiary`
  - `WarningTextBrush` → `Warning`
  - `SuccessTextBrush` → `Success`
- Use `ThemeResource` (not `StaticResource`) for theme-varying brushes so Light/Dark switching updates live.

### 2.2 Semantic color tokens (Dark primary / Light alternative)

| Token | Dark value | Light value | Usage |
|---|---|---|---|
| `SurfaceCanvas` | `#0E1412` | `#F4F6F3` | App window background / page canvas |
| `SurfaceBase` | `#151D1A` | `#FFFFFF` | Navigation pane, cards, inputs, primary panels |
| `SurfaceMuted` | `#1B2521` | `#ECF1ED` | Secondary panels, hover fills, quiet rows |
| `SurfaceRaised` | `#222E29` | `#FFFFFF` | Dialogs, flyouts, command surfaces, selected hero band |
| `OverlayScrim` | `#050A08` @ 64% | `#0E1A15` @ 40% | Modal/dialog scrim |
| `BorderSubtle` | `#2A3832` | `#D8E0DA` | Decorative card/dividers; never sole indicator of an interactive control |
| `BorderStrong` | `#6F897E` | `#667A70` | Input/control boundaries needing ≥3:1 non-text contrast |
| `TextPrimary` | `#F1F5F2` | `#14201B` | Headings, titles, body |
| `TextSecondary` | `#B6C4BC` | `#455850` | Supporting body, metadata where emphasis is needed |
| `TextTertiary` | `#87988F` | `#5E7067` | Captions, hints, timestamps (passes 4.5:1 on surfaces) |
| `AccentPrimary` | `#6AD4B8` | `#176C5C` | Primary actions, brand mark, links, selected bar |
| `AccentHover` | `#82E0C6` | `#12594C` | Hover for filled primary actions / accent links |
| `AccentPressed` | `#55BFA4` | `#0E473D` | Pressed primary actions |
| `AccentSubtle` | `#193B33` | `#DDF2EB` | Selected nav/item fill, quiet accent pills, chips |
| `OnAccent` | `#08211B` | `#FFFFFF` | Text/icons on `AccentPrimary` filled controls |
| `Success` | `#6FD08C` | `#1D7A4A` | Submitted/turned-in, completed actions |
| `SuccessSubtle` | `#173526` | `#E2F3E8` | Success badge/banner background |
| `Warning` | `#E8B45C` | `#8A5A00` | Due soon, warnings, non-fatal notices |
| `WarningSubtle` | `#3A2D16` | `#FAF0D9` | Warning badge/banner background |
| `Danger` | `#F27D84` | `#B3262E` | Overdue, destructive actions, errors |
| `DangerSubtle` | `#3D1D21` | `#FBE5E7` | Danger badge/banner background |
| `Info` | `#7CB8F0` | `#245F9E` | Informational notices, returned/neutral info |
| `InfoSubtle` | `#1B2F44` | `#E2EEF9` | Info badge/banner background |
| `FocusRing` | `#9BEAD8` | `#0F6B5C` | Keyboard focus outline (2px outline, 2px offset) |
| `DisabledSurface` | `#1C2521` | `#E7ECE8` | Disabled control fill (also reduce opacity/use system conventions) |
| `DisabledText` | `#7C8A82` | `#6F7D75` | Disabled labels (not for required content) |

### 2.3 Course accent palette (decorative identity only)

Course accent is derived deterministically from the course ID (stable across Dashboard, Courses, Assignments, Announcement, Plan) and used for a small glyph tile/initial chip and optional 3px accent strip. It must always be paired with the course name and never used to encode status or urgency.

| Token | Dark accent | Light accent | Suggested character |
|---|---|---|---|
| `CourseAccent1` | `#58C7B0` | `#167A69` | Tide teal |
| `CourseAccent2` | `#6FB6E8` | `#1F6DA3` | Sky |
| `CourseAccent3` | `#A99BE8` | `#5B4AA8` | Iris |
| `CourseAccent4` | `#E48FA4` | `#A23B5E` | Rose |
| `CourseAccent5` | `#E3B05E` | `#8A5A00` | Amber |
| `CourseAccent6` | `#9BC96B` | `#4F7A21` | Fern |
| `CourseAccent7` | `#EE937A` | `#A34A31` | Coral |
| `CourseAccent8` | `#8DA7F0` | `#3E56A8` | Indigo |

Implementation rule: create `CourseAccentX` and complementary `CourseAccentXSubtle` chip surfaces per theme and validate glyph text contrast on the subtle surface in both themes; the glyph initials should use the accent/strong readable text token, not a low-contrast tint.

### 2.4 Calculated contrast verification of the proposed palette

Ratios below were calculated with the WCAG 2.x relative-luminance formula during this planning mission for the key token pairs. They still require confirmation in the running app (with real WinUI control styles, disabled states and high contrast) using Accessibility Insights.

| Pair | Dark | Light |
|---|---:|---:|
| `TextPrimary` on `SurfaceCanvas` | 16.93:1 | 15.43:1 |
| `TextSecondary` on `SurfaceCanvas` | 10.30:1 | 6.99:1 |
| `TextTertiary` on `SurfaceCanvas` | 6.14:1 | 4.84:1 |
| `TextPrimary` on `SurfaceBase` | 15.61:1 | 16.77:1 |
| `TextSecondary` on `SurfaceBase` | 9.50:1 | 7.60:1 |
| `TextTertiary` on `SurfaceBase` | 5.66:1 | 5.26:1 |
| `TextTertiary` on `SurfaceMuted` / `SurfaceRaised` | 5.19:1 (Muted) / 4.64:1 (Raised) | 4.61:1 (Muted) |
| `AccentPrimary` on `SurfaceBase` | 9.59:1 | 6.29:1 |
| `OnAccent` on `AccentPrimary` | 9.43:1 | 6.29:1 |
| `Success` on `SuccessSubtle` | 7.04:1 | 4.63:1 |
| `Warning` on `WarningSubtle` | 7.09:1 | 5.23:1 |
| `Danger` on `DangerSubtle` | 5.76:1 | 5.40:1 |
| `Info` on `InfoSubtle` | 6.49:1 | 5.56:1 |
| `FocusRing` on `SurfaceCanvas` / `SurfaceBase` | 13.44:1 / — | — / 6.41:1 |
| `BorderStrong` against surfaces (non-text ≥3:1 target) | 4.54–4.93:1 | 4.01–4.58:1 |

`BorderSubtle` ratios are intentionally below 3:1 and are reserved for decorative card outlines/dividers; interactive boundaries use `BorderStrong`. Disabled states are exempt from WCAG contrast minimums but should remain legible and never used to hide required information.

---

## 3. Dark and Light Themes

### 3.1 Theme policy

- **Dark is the primary theme for FreeTeachClass Beta.** The visual identity, marketing/demo screenshots and default first-run experience are designed dark-first.
- **Light is a full alternative theme**, not an inverted afterthought: it uses soft cool paper surfaces (`#F4F6F3` canvas, white panels) with deep spruce text and darker accessible accents.
- **System** remains available in Settings as a user preference option (preserving the existing three-option capability); on first run with no saved preference, Beta should default to **Dark**. This default choice requires approval because it changes current `System` default behavior.
- **Theme persistence:** existing defect K1 must be fixed in stabilization (`ThemeService.Load()` called at startup before `ApplyTo`). Theme changes must apply immediately through `ThemeResource` brushes without restarting.
- **High contrast:** add a `HighContrast` theme dictionary or map to Windows system color brushes (`SystemColorWindowColor`, `SystemColorWindowTextColor`, `SystemColorHighlightColor`, `SystemColorHotlightColor`, etc.) so Windows contrast themes remain legible. Never hard-code colors over system focus/high-contrast styles. Validate with Windows Contrast Themes during redesign phases.

### 3.2 Surface hierarchy

| Layer | Token | Role |
|---|---|---|
| Canvas | `SurfaceCanvas` | Window/page background behind all content |
| Base | `SurfaceBase` | Sidebar, standard cards, settings rows, inputs |
| Muted | `SurfaceMuted` | Hover states, nested/secondary panels, quiet separators-by-fill |
| Raised | `SurfaceRaised` | Dialogs, flyouts, hero/attention band, command surfaces |
| Scrim | `OverlayScrim` | Dimming behind modal content |

- Prefer tonal separation and 1px `BorderSubtle` borders over drop shadows. Shadows are reserved for system dialogs/flyouts/menus.
- Dark surfaces avoid pure black; Light surfaces avoid pure white canvas glare. Card `SurfaceBase` may be pure white on light canvas.
- Course/status accents are small-area signals, never full-page backgrounds (except subtle tinted hero/empty states where contrast is verified).

### 3.3 Theme application rules

- Use `ThemeResource` for all theme-varying brushes; reserve `StaticResource` for layout constants and non-varying styles.
- Test every page in **Dark**, **Light**, and **High Contrast**, plus runtime switching Light → Dark → Light without restarting.
- Keep status semantics identical across themes (same token names, same icon/text pairing); only values change.
- Existing legacy brush keys stay aliased during migration to avoid breaking current pages.

---

## 4. Typography

### 4.1 Typeface

Use the Windows 11 system family **Segoe UI Variable** (`Segoe UI Variable Display` for large display/page titles, `Segoe UI Variable Text` for UI/body, `Segoe UI Variable Small` where appropriate), with **Segoe UI** as fallback on systems where variable fonts are unavailable. No custom/downloaded font dependency is introduced.

### 4.2 Type ramp

| Role / style token | Size / line-height | Weight | Primary usage |
|---|---|---|---|
| `DisplayTextStyle` | 32 / 40 px | SemiBold | Welcome product wordmark, very large hero moments |
| `PageTitleStyle` | 26 / 34 px | SemiBold | Page header titles (existing key retained/aliased) |
| `SectionTitleStyle` | 18 / 26 px | SemiBold | Card group/section headings (existing key retained/aliased) |
| `CardTitleStyle` | 15 / 21 px | SemiBold | Assignment/course/announcement card titles |
| `BodyTextStyle` (alias `BodyWrapStyle`) | 14 / 20 px | Regular | Descriptions, chat text, settings, standard UI copy |
| `BodyStrongTextStyle` | 14 / 20 px | SemiBold | Emphasized inline labels, selected item text |
| `CaptionTextStyle` (alias `CaptionSecondaryStyle`) | 12 / 16 px | Regular | Metadata, timestamps, helper text, hints |
| `OverlineTextStyle` | 11 / 16 px | SemiBold | Nav group labels, stat labels, field/section overlines (avoid forced uppercase in ru/uk; optional letter-spacing in en only) |
| `StatValueStyle` | 28 / 34 px | SemiBold | Dashboard stat tile values (existing key retained/aliased) |
| `CodeTextStyle` (optional) | 13 / 18 px | Regular (monospace fallback) | Only if code/log blocks are later surfaced; not required now |

### 4.3 Typography rules

- Maximum reading width ≈ 72 characters for long descriptions/announcements; wrap text, never clip required content.
- Avoid fixed-height text containers; allow wrapping and test Russian/Ukrainian expansion (typically longer than English) and 200% text scaling.
- Use weight/color hierarchy first; avoid underline except links and avoid italics for UI emphasis.
- Use `AutomationProperties.HeadingLevel` on page/section titles to expose the visual hierarchy to assistive technology.
- Keep existing style keys working during migration; new style names can alias or replace incrementally.
- Tables/numbers in stats use tabular alignment where available; percentage/point formatting stays localized by existing helpers/formatting rules.

---

## 5. Spacing and Radii

### 5.1 Spacing scale (4px base)

| Token | Value | Typical usage |
|---|---:|---|
| `Space1` | 4 px | Icon-to-caption micro gap, badge inner vertical padding |
| `Space2` | 8 px | Inline icon/text gaps, compact control spacing |
| `Space3` | 12 px | Related control gap, list item inner grid gap, compact card padding |
| `Space4` | 16 px | Standard gap between controls/cards in a group; compact page padding |
| `Space5` | 20 px | Standard card inner padding (desktop), component padding |
| `Space6` | 24 px | Section vertical gap; wide page top/bottom padding |
| `Space8` | 32 px | Wide page horizontal padding; major block separation |
| `Space10` | 40 px | Large section separation / empty-state breathing room |
| `Space12` | 48 px | Welcome/hero spacing only |

### 5.2 Layout and spacing usage

- **Content max width:** 1120 px centered for reading/workspace pages; Settings max width 760 px; Welcome max width 560 px.
- **Page padding:** wide (≥1008 px): 32 px horizontal / 24 px vertical; medium: 24 px; compact (<640 px): 16 px.
- **Section spacing:** 24 px typical (`Space6`); 32 px between major dashboard bands.
- **Card padding:** 20 px desktop / 16 px compact.
- **Grid gaps:** 16 px between major cards (`Space4`), 12 px compact.
- **Sidebar:** 248 px expanded; 64 px compact icon rail.
- **Breakpoints:** Compact `< 640 px`, Medium `640–1007 px`, Expanded `≥ 1008 px`. Navigation adapts via WinUI `NavigationView` display modes; content stacks vertically in compact mode.
- **Density:** default comfortable for student reading; avoid cramped admin-table density.

### 5.3 Radii, borders and elevation

| Token | Value | Usage |
|---|---:|---|
| `RadiusXS` | 4 px | Tiny tags/keyboard hint chips, progress bars |
| `RadiusSM` | 8 px | Buttons, inputs, combo boxes, segmented controls, small inner panels |
| `RadiusMD` | 12 px | Cards, list rows, assignment cards, nav selected pill |
| `RadiusLG` | 16 px | Dialogs, hero/attention panels, Welcome card, course glyph tiles larger sizes |
| `RadiusPill` | 999 px | Status pills, filter chips, circular avatars/badges |

- **Borders:** 1 px `BorderSubtle` on cards/panels; `BorderStrong` for input/control outlines that need non-text visibility; focus outline 2 px `FocusRing` with 2 px offset.
- **Elevation:** cards are flat with border/tonal separation; dialogs/flyouts/menus use Windows system elevation; no heavy drop shadows on list items.
- **Motion tokens:** `DurationFast` 100ms (pressed), `DurationNormal` 160ms (hover/selection/page fade), `DurationSlow` 220ms (dialogs/entrance); ease-out. Honor reduced motion.

---

## 6. Navigation Design

### 6.1 Shell structure

Keep WinUI 3 `NavigationView` as the accessible shell host (preserves standard keyboard/screen-reader behavior and Windows conventions), restyled to the Spruce visual language. Preserve existing `PageKey` enum values and DI page/viewmodel composition; do not restructure the layers.

```
Welcome (pre-auth, full-window, no sidebar)
   │ after sign-in / restore
   ▼
Main shell (NavigationView)
├─ Pane header: [FreeTeachClass mark + wordmark]  (compact: mark only)
├─ Group: WORKSPACE
│  ├─ Home ............... DashboardPage       [default landing]
│  └─ Plan ............... PlanPage
├─ Group: CLASSROOM
│  ├─ Courses ............ CoursesPage
│  ├─ Assignments ........ AssignmentsPage
│  │   └─ Assignment detail → AssignmentDetailPage (not a sidebar item; has Back)
│  ├─ Announcements ...... AnnouncementsPage
│  └─ Lessons ............ UpcomingLessonsPage
├─ Group: TOOLS
│  └─ Assistant .......... AssistantPage
└─ Footer
   ├─ Account chip (initials/avatar + name) → Settings
   └─ Settings ............ SettingsPage
```

- Destination labels are localized (`Nav_*` keys or equivalent); `PageKey` names remain unchanged.
- **Welcome** is full-window focused onboarding and never shows the sidebar.
- **AssignmentDetail** is reached from Dashboard, Assignments, or Plan and shows no selected sidebar item (it is not a sidebar destination). Back returns to Assignments by default during stabilization; an origin-aware back can be a later approved enhancement.

### 6.2 Pane visuals and interaction

| State | Treatment |
|---|---|
| Pane surface | `SurfaceBase`, 1px right divider `BorderSubtle`; optional subtle brand header |
| Group labels | `OverlineTextStyle`, `TextTertiary`, 20px left padding; collapsed rail hides labels and uses tooltips/automation names |
| Item (default) | 40 px min height, radius 8, transparent background, `TextSecondary` label, 20px icon |
| Item (hover) | `SurfaceMuted` fill |
| Item (pressed) | `SurfaceMuted` fill with subtle darkening / pressed accent-tinted state |
| Item (selected) | `AccentSubtle` fill + **3px `AccentPrimary` leading bar** (inside a rounded selected pill) + `AccentPrimary` icon + SemiBold label in `TextPrimary` |
| Item (focus) | 2px `FocusRing` outline with 2px offset, visible over any background |
| Disabled | Reduce opacity/token; not used for standard navigation |
| Pane width | Expanded 248 px; compact rail 64 px; `NavigationView` Auto/adaptive behavior; no fixed 230px-only layout |
| Footer | Account chip with initials/avatar fallback, name (ellipsis) and Settings affordance; compact rail shows avatar/initials with tooltip |

### 6.3 Content header (`PageHeader`)

- Every page gets a consistent header area inside the content canvas: page title (PageTitleStyle, heading semantics), optional subtitle/context line, action slot on the right (e.g., Refresh for data pages), and optional Back slot for detail pages.
- **Sync status pill** in the header or dashboard subtitle: shows last sync time and state (`Synced`, `Syncing…`, `Sync issue`) with icon + text; no invented real-time indicators.
- No global search box, notification bell, or avatar menu placeholders until those features are actually implemented. Reserve space in the roadmap; do not render nonfunctional controls.
- Responsive: action buttons wrap below the title on compact widths rather than clipping; title wraps instead of truncating essential page names.

### 6.4 Navigation behavior rules

- Preserve existing startup routing: silent restore → Dashboard; otherwise → Welcome.
- Preserve `PageLoader` start/cancel lifecycle; pages remain navigable without code-behind business logic.
- Selected state is driven by `NavigationView` selection or page navigation; `AssignmentDetail` leaves no nav item selected.
- Keyboard: standard `NavigationView` arrow/Enter/Space navigation; every rail item has a localized accessible name; pane collapse/expand control has an accessible name/tooltip.
- Motion: gentle 160ms fade/slide when switching pages (once, transform/opacity only if approved); no persistent animation.

---

## 7. Dashboard Design

### 7.1 Purpose

The Dashboard (Home) should feel like a **personal workspace overview** — what needs attention now, where to go next — not a wall of counters or fake widgets. Every element must reflect real cached/synced data and real navigation.

### 7.2 Information architecture (wide layout, ≥1008 px)

```
┌ PageHeader ──────────────────────────────────────────────────────────────┐
│ Greeting: "Good evening, {UserName}"       [Sync status pill] [Refresh] │
│ Caption: last sync time / sync issue summary (inline, actionable)        │
└──────────────────────────────────────────────────────────────────────────┘

┌ Needs attention (Raised hero band, RadiusLG, subtle accent edge) ────────┐
│ Overdue / due-today assignments, each row: course glyph + title +       │
│ due state badge (Overdue / Due today) + open chevron; click → detail    │
│ If none: calm positive EmptyState ("Nothing due today")                 │
└──────────────────────────────────────────────────────────────────────────┘

┌ Stat tiles (3 equal cards, real data only) ──────────────────────────────┐
│ Courses: {N}     Active assignments: {N}     Nearest deadline: {text}   │
└──────────────────────────────────────────────────────────────────────────┘

┌ Main column (Today & upcoming list) ──────────┬─ Right rail (Shortcuts) ──┐
│ "Today" list of deadline entries from         │ Real navigation actions:  │
│ DashboardService.TodayEntries:                │  • Open Plan              │
│  • Course glyph + assignment title            │  • Ask Assistant          │
│  • Course name, due text, overdue state       │  • Browse Courses         │
│  • Click title/row → AssignmentDetail         │  (no fake progress/XP)    │
│ Empty: calm EmptyState with no fake data      │  Sync summary caption     │
└───────────────────────────────────────────────┴───────────────────────────┘
```

- **Remove all three stale "Coming soon" stub cards permanently.** Do not replace them with fake XP progress, planner teasers or disabled promotional tiles. Optional real shortcuts to existing Assistant/Plan/Courses are allowed because those features exist.
- **Needs attention** uses existing snapshot data (`TodayEntries` includes due-today and overdue per `DashboardService`); do not invent new metrics in the UI. If richer "upcoming" data is wanted later, extend `DashboardService` with tests and document the change.
- **Stats** keep the existing three values (course count, active assignment count, nearest deadline) — real `DashboardService.BuildSnapshot` data. Label styles use OverlineTextStyle + StatValueStyle.
- Right rail shortcuts are real navigation actions only: Open Plan, Ask Assistant, Browse Courses. They can be simple cards/buttons with icons, hover/focus states and no fake status.

### 7.3 Responsive behavior

- **Expanded:** hero band full width; three stat tiles in a row; main list (roughly 2/3 width) + shortcuts rail (1/3 width).
- **Medium:** hero band full width; stats in a row or 2+1 wrap; main list and shortcuts stack vertically.
- **Compact:** everything single-column; hero/list rows wrap metadata; Refresh becomes an icon+label button or appropriately sized control (still with accessible name); padding 16px.

### 7.4 States

| State | Design behavior |
|---|---|
| **First load (no cached content yet)** | Skeleton blocks in stat tiles and list area (static if reduced motion) plus subtle progress in sync pill; no misleading zeros — show placeholder shapes until data available. |
| **Refreshing with cached data** | Keep cached content visible; disable duplicate Refresh with busy indicator in button/sync pill; do not blank the page. |
| **Populated** | Show real snapshot counts, Nearest deadline, Today entries and shortcuts. |
| **Empty (no courses/no assignments)** | Friendly `EmptyState`: original geometric glyph, title ("Your workspace is empty" / localized), explanation, primary action appropriate to context (Sync now / Open Settings / Connect). No fabricated demo data. |
| **Sync error / partial failure** | `NoticeBanner` (Warning/Danger) with message + Retry action (`RefreshCommand`); cached content remains underneath; partial raw-errors mapped via localized `ErrorMessages`. |
| **All clear (no deadlines today)** | Calm positive empty state inside Needs attention and/or Today section (e.g., "Nothing due today — you're clear."). |

### 7.5 Data and implementation notes

- Bind to existing `DashboardViewModel` properties (`UserName`, `LastSyncText`, `StatusMessage`, `CourseCountText`, `ActiveAssignmentCountText`, `NearestDeadlineText`, `TodayEntries`, `HasTodayEntries`, `HasNoTodayEntries`, refresh command). Add only small presentation properties needed for the new layout (e.g., sync pill state, hero list); keep business calculation in `DashboardService`.
- All new labels/copy go to en/ru/uk resource files with key parity.
- No new dependencies; no charts/graph libraries. If graphs are desired later, that is separate scope with approval.
- Keyboard order: Refresh → Needs attention items → Today list items → shortcut actions; each interactive row has an accessible name including assignment title and course.

---

## 8. Course and Assignment Cards

### 8.1 Course card

**Anatomy**

```
┌───────────────────────────────────────────────┐  SurfaceBase, RadiusMD (12), 1px BorderSubtle
│ [TM]  Course name (CardTitle, max 2 lines)    │  Glyph: 32–40px rounded tile, deterministic
│       Section · Room (Caption, TextTertiary)  │  CourseAccentX background/ink + initials
│       [N assignments] (Caption/meta)          │  Count text localized with plural rules
└───────────────────────────────────────────────┘
```

- **Visual identity:** course accent glyph tile with 1–2 initials; optional 3px accent strip along the card's leading edge; accent comes from deterministic course ID hash, same course = same accent everywhere.
- **Content:** real data only — `Course.Name`, `Section`/`Room` joined with `·`, assignment count from cached assignments. No fake progress bars, grades or teacher names.
- **Interaction (initial redesign):** informational card, **not clickable** and with no hover/pressed affordance, because there is no course detail or course-filtered navigation in current functionality. When course-card navigation is approved and implemented (pre-filtered Assignments or a new detail page), upgrade to an interactive card/button with hover/pressed/focus states and an explicit accessible name so affordance matches behavior.
- **Layout:** grid on expanded widths (min card width ≈ 260–280px, 16px gaps), single column on compact; padding 20px (16px compact); wrapping title; no fixed height.
- **Empty state:** shared `EmptyState` ("No courses yet" + Sync/Refresh action when signed in).
- **Loading:** skeleton glyph/title lines while first load; cached cards remain during refresh.

### 8.2 Assignment card / row (list)

Used across Assignments list and Dashboard/Plan variants (shared subcomponents and tokens, template variation allowed per context).

**Anatomy (standard list row)**

```
┌──────────────────────────────────────────────────────────────────────────┐
│ [Course glyph]  CourseName · Topic (Caption/meta)     [StatusBadge]     │
│ Assignment title (CardTitle, 1–2 lines, link/interactive)               │
│ Description preview (Body, 2 lines max, TextSecondary)                  │
│ [icon] Due text (semantic emphasis)   [icon] Materials count            │
└──────────────────────────────────────────────────────────────────────────┘
```

- **Card surface:** `SurfaceBase`, 1px `BorderSubtle`, `RadiusMD` 12px, padding 16–20px; hover only when the card is actually clickable. A subtle course accent strip (3px) can reinforce course identity, never status.
- **Title & action:** card/row is clickable to open AssignmentDetail (existing `OpenCommand` pattern); the title or an explicit open target should have a clear accessible name ("Open assignment {title}"). Avoid nested clickable links inside a clickable row if it creates ambiguous focus targets — use one primary action for the row and separate explicit external link only where required (assignment detail).
- **Metadata:** localized due text from `DateText` (with overdue/today wording), work type, topic, materials summary; wrap safely in compact widths.
- **Status badges:** include text and optional icon; never color alone:

| Status | Suggested tone | Icon/meaning | Notes |
|---|---|---|---|
| Turned in / Submitted | `Success` / `SuccessSubtle` | Check | Show grade/late context on detail |
| Returned | `Info` / `InfoSubtle` | Return arrow/info | Distinct from turned in |
| New | `AccentPrimary` / `AccentSubtle` | Sparkle/new glyph | Uses publication window |
| Overdue | `Danger` / `DangerSubtle` | Clock/warning | Only when due in past and not submitted |
| Not submitted | neutral (`TextTertiary`/`SurfaceMuted`) | Empty circle/minute | Can be shown in filters/detail; avoid badge noise on every row if not helpful |
| Due soon (optional) | `Warning` / `WarningSubtle` | Clock | Optional; only if wording derived from existing DateText/real data; not a new computed system without tests |

- **Due emphasis:** overdue uses `Danger` text/icon + explicit "Overdue" wording, never red alone; due today/tomorrow can use `Warning` in addition to text; normal due date uses `TextSecondary`/`TextTertiary`.
- **States:** default, hover (`SurfaceMuted`), pressed (`SurfaceMuted` + slightly stronger border), focus (`FocusRing` 2px offset), disabled (not typical for assignment rows), skeleton loading, empty state (distinguish "No assignments yet" from "No assignments match these filters" with a "Clear filters" action on Assignments page).
- **Virtualization:** the redesigned list should use virtualized WinUI containers (`ListView`/`ItemsRepeater` as appropriate) inside the page scroll instead of nested `ScrollViewer` + `ItemsControl`; preserve existing item command pattern and `x:DataType` compiled bindings.
- **Plan variant:** chronological entries use a compact row with date/due emphasis; assignment entries invoke in-app `OpenCommand` (fixes I2); external Classroom link is secondary and validated.

### 8.3 Assignment detail summary (hero)

- **Header:** Back button (accessible name, returns to Assignments by default), title (PageTitleStyle / large title, wraps), course glyph/name, metadata row: due state, work type, max points. No overlapping fixed horizontal rows on narrow widths — use wrapping metadata.
- **Primary action:** **"Open in Google Classroom"** accent button/link with persistent caption ("You'll turn in this work on Google Classroom." localized). Enabled only with valid official `AlternateLink` validated by the shared resolver; if missing/invalid show inline `NoticeBanner`/helper message and disable the action, never fabricate a URL. This is the only submission action in Beta.
- **Read-only status card:** status line/badge (turned in/returned/reclaimed/not turned in/no submission/grade/late), existing attachments list (`MaterialList`), loading/error inline states; no file picker, link box or submit/turn-in controls.
- **Secondary action:** "Ask AI" (with context disclosure), materials list, description reading surface.
- **After returning from browser:** no success claim; optional subtle note that status refreshes on next sync, as approved.

---

## 9. Reusable Components

All components live in the App layer (`FreeTeachClass.App`), bind only to ViewModels/plain view data, contain no Google/API/business logic, use compiled `x:Bind` with `x:DataType`, and source all visible strings from `.resw` in en/ru/uk. New folders/files are created only during an approved implementation phase.

| Component | Purpose / anatomy | Key variants & states | Implementation notes |
|---|---|---|---|
| **Theme resources** (color/typography/dimension dictionaries) | Single source of semantic tokens, aliases and legacy brush keys | Light / Dark / HighContrast | `ThemeDictionaries`; `ThemeResource` for brushes; keep old keys as aliases during migration |
| **`PageHeader`** | Page title, optional subtitle/context, Back slot, actions slot, sync status slot | Default page; detail page with Back; compact wrapping | Consumes `PageTitleStyle`; sets heading level; action slot supports Refresh/busy state |
| **`AppCard` / `SectionCard`** | Standard surface container (border, radius 12, padding 20/16, optional header + trailing action) | Standard, raised/attention, interactive (only when clickable), compact | Evolves existing `CardStyle`; flat border-led; no shadow |
| **`StatusBadge`** | Text + optional icon pill/badge with semantic tone | Neutral, Accent, Success, Info, Warning, Danger; compact/default | Text required; color never sole carrier; pill radius; high-contrast safe |
| **`CourseGlyph`** | Deterministic course identity tile with 1–2 initials + accent | Sizes 24/32/40; optional subtle background | Hash course ID → `CourseAccent1..8`; accessible name = course name; decorative when name adjacent |
| **`MetaRow` / `MetaItem`** | Wrapping metadata line with icon + text and separators | Compact/regular; wrap on narrow | Caption/Body tokens; icons decorative; accessible text reading order |
| **`AssignmentCard` / assignment row templates** | Assignment list item (see §8.2) | Standard list row; compact dashboard/today row; Plan row variant | `x:Bind`, item `OpenCommand`, status badge + due/meta; virtualization-friendly |
| **`CourseCard`** | Course overview card (see §8.1) | Informational; future interactive | No hover/click affordance until navigation exists |
| **`NoticeBanner` / `ErrorBanner`** | Inline message surface for info/warning/error/partial-sync with optional action | Info/Warning/Danger/Success; closable/actionable | Wraps `InfoBar` or custom border; keeps error color + icon + text; action button (Retry/Settings) |
| **`EmptyState`** | Geometric glyph + title + description + optional primary action | True empty; filtered-empty; all-clear positive; error-empty | Distinguishes no data vs no filter matches; no fake data |
| **`LoadingState` / skeleton primitives** | Skeleton blocks/rows, inline progress ring, busy overlay/button state | First-load skeleton; refresh-with-content; reduced-motion static variant | Stable layout sizes to avoid jumps; no endless decorative pulses |
| **`FilterBar`** | Responsive filter control group with labels, active summary, Clear filters action | Expanded inline row; compact stacked/collapsible | Reuses ComboBox/buttons styled to tokens; used on Assignments/Announcements |
| **`MaterialList`** | Consistent material/attachment rendering: title, kind label, host text, link vs plain text | Link / non-link; compact/full | Reuses existing `AssignmentMaterialViewModel`/factory mapping; external links validated |
| **`SettingsRow` / `SettingsSection`** | Consistent settings layout: label, description, control, inline status/help | Default, invalid/error, saved/busy | Used in Settings redesign; avoids ad-hoc grids |
| **`AccountChip`** | Initials/avatar fallback + name/email truncated; click → Settings | Expanded / compact rail | Initials computed locally; no external avatar dependency; accessible name includes account/settings purpose |
| **`SyncStatusPill`** | Last-sync + state indicator (synced/syncing/error) | Synced, Syncing, Error/Partial | Icon + text; localized timestamps; optional retry action in header |
| **`ExternalClassroomAction`** (pattern/component) | Primary external action + caption + missing-link explanation state | Valid link; missing/invalid link (disabled + warning); busy | Wraps validated URI launch; never fabricates URL/success; localized caption; used on Assignment Detail (and secondary contexts later) |

**Existing reusable pieces retained:** `LinkTextBlock` (restyled link color/focus, still used for descriptions/announcement text), converters (`BooleanToVisibilityConverter` etc.), `PageLoader`, `L` localization helpers, `DateText`, `CalendarLinkBuilder`, `LinkTextParser`, `ErrorMessages`, `AssignmentItemFactory`/item VMs (presentation mapping only), `ThemeService` (fix startup load), `PageKey`/`INavigator`. Do not duplicate business logic in controls or create per-page design systems.

**Component conventions:**

- Prefer styles/templates and small reusable controls over copy-pasting XAML; avoid premature abstraction — promote a pattern to a shared component once it is reused on multiple pages or clearly required by this system.
- Every component supports Dark/Light/High Contrast, keyboard focus, disabled/busy/error where applicable, and localized strings with text expansion room.
- No new dependency; use built-in WinUI controls and existing CommunityToolkit.Mvvm patterns.
- Keep legacy style keys (`CardStyle`, `PageTitleStyle`, `SectionTitleStyle`, `StatValueStyle`, `CaptionSecondaryStyle`, `BodyWrapStyle`) valid as aliases throughout migration.

---

## 10. Interaction States

### 10.1 State matrix

| State | Visual treatment | Motion | Notes |
|---|---|---|---|
| **Default / Rest** | Token surface, `TextPrimary`/`TextSecondary`, subtle border | None | Clear affordance only for truly interactive elements |
| **Hover** | `SurfaceMuted` fill for neutral/ghost items; `AccentHover` for filled accent buttons; links accent underline optional | 100–120ms ease-out | Only on interactive elements; informational cards have no hover state |
| **Pressed** | `AccentPressed` for accent buttons; darker `SurfaceMuted`/accent tint for rows/nav; no dramatic scale | 80–100ms | Must remain readable |
| **Focus (keyboard / visible)** | 2px `FocusRing` outline with 2px offset; optionally inner contrasting ring in High Contrast | Instant/≤100ms | Never removed; visible on buttons, links, inputs, cards, nav items, filter chips, dialog controls |
| **Selected** | Nav: `AccentSubtle` fill + 3px leading accent bar + SemiBold label + accent icon. Filters: `AccentSubtle` fill + `AccentPrimary` border/text or filled accent chip with `OnAccent` | 120–160ms | Selection not communicated by color alone (bar/weight/check icon) |
| **Disabled** | `DisabledSurface`/reduced opacity + `DisabledText`; no hover/pressed/focus activation | None | Used only when unavailable; when an action is unavailable due to missing link/data, explain why nearby rather than silently disabling |
| **Busy / Loading** | Inline `ProgressRing`/progress bar; button shows spinner + disabled repeat activation; keep existing content visible while refreshing; skeleton for first load | Indeterminate allowed; shimmer disabled under reduced motion | Never block whole page for a refresh; always provide cancel where operation is long (e.g., Assistant Send) |
| **Error / Invalid** | `Danger` text + icon + inline message near control; `NoticeBanner` with optional Retry; invalid input uses `BorderStrong`/danger accent + helper text | Subtle/instant | Errors announced to assistive tech; never rely on red border only |
| **Success / Confirmation** | `Success` icon + text/banner for real completed local actions | 150ms fade optional | External Google actions must not show a fabricated in-app "Submitted" success state |
| **Read-only / Informational** | Flat surface, muted metadata, no hover/pressed/focus-activation | None | Used for course cards until clickable, status displays, materials without URL |

### 10.2 External action and feedback rules

- External links open in the system default browser after URI validation; no auto-navigation without explicit user activation.
- After returning from Google Classroom, status remains what Google reports until next read/sync; show at most a neutral hint that status refreshes on next sync, never a success toast implying FreeTeachClass submitted the work.
- Copy/save confirmations appear inline near the action (Settings status text) and are announced via accessible live region where implemented.
- Destructive actions (Delete AI key; future confirmed sign-out) require clear labeling; confirmation dialogs are reserved for irreversible/destructive actions or complex decisions, using `ContentDialog` with proper `XamlRoot`, Escape/close handling and focus return.
- No infinite/looping animation except indeterminate progress; all interaction transitions avoid layout jank and respect reduced motion.

---

## 11. Accessibility Requirements

FreeTeachClass must target **WCAG 2.1 AA** for the desktop experience and follow Windows accessibility conventions. These requirements are acceptance criteria for every redesign phase, not a final polish task.

### 11.1 Color and contrast

- Body text ≥ **4.5:1**; large text (≥18.66px bold / 24px regular equivalent) ≥ **3:1**; meaningful icons, focus indicators and control boundaries ≥ **3:1** against adjacent colors.
- The proposed palette's key pairs are calculated in §2.4; re-verify in the actual UI in Dark, Light and High Contrast using Accessibility Insights. Decorative `BorderSubtle` is not used as the sole boundary of an interactive control.
- Status/priority is never conveyed by color alone: always include text and/or icon (e.g., "Overdue" + warning icon + danger tone). Course identity always includes the course name, not only a colored glyph.
- High Contrast themes: provide a `HighContrast` dictionary or defer to system brushes; do not hard-code colors that override system contrast; preserve visible focus/borders/icons.

### 11.2 Keyboard and focus

- Every interactive control is reachable and operable using keyboard only, in a logical tab order matching visual order; no keyboard traps (including in `ContentDialog`/flyouts).
- Visible focus indicator on every focusable element: 2px `FocusRing` outline with 2px offset (or system high-contrast equivalent), never removed or hidden behind containers.
- Standard activation: Enter/Space on buttons/links, arrow keys in navigation/ComboBox/lists as provided by WinUI; Escape closes dialogs/flyouts and restores focus to the invoking control.
- `ContentDialog`s set `XamlRoot`, support keyboard dismissal and return focus on close; the lesson edit dialog and any future confirmation dialogs must pass this check.
- Provide a way to skip repeated navigation (e.g., skip-to-content action) if shell complexity grows; at minimum ensure logical focus order starts at page content actions/headings sensibly.

### 11.3 Screen readers and semantics

- Icon-only buttons (Refresh, Back, Clear chat/context, dialog close, etc.) require localized `AutomationProperties.Name`.
- Page/section titles use `AutomationProperties.HeadingLevel`; lists expose item names/roles; status changes/errors are announced via live-region/`AutomationPeer` patterns where supported.
- Interactive cards/rows have clear accessible names including context (e.g., "Open assignment {title}, {course}"); decorative icons/glyphs are excluded from the accessibility tree (`AccessibilityView="Raw"`/`AutomationProperties.AccessibilityView="Raw"` as appropriate).
- Dialog titles and field labels are programmatically associated; validation messages are announced and linked to fields.
- All accessibility strings are localized in en/ru/uk where applicable.

### 11.4 Layout, scaling and targets

- Support Windows text scaling at least to **200%** without clipped, overlapping or unreachable text/controls; avoid fixed heights, use wrapping and flexible layouts.
- Minimum interactive target **32×32 px**; prefer **40×40 px** for primary navigation/actions; maintain adequate spacing between adjacent targets.
- Content reflows cleanly across Compact/Medium/Expanded breakpoints and high DPI; no horizontal scrolling for essential page content.
- 1px decorative borders may disappear in High Contrast; ensure system/strong borders and state indicators remain.

### 11.5 Motion, media and localization

- Respect reduced-motion settings: disable non-essential fades/slides/skeleton shimmer; keep necessary progress indication.
- No flashing or auto-playing decorative animation; no audio/video dependencies.
- All user-visible strings in en/ru/uk with matching keys; no raw keys or hard-coded user-facing strings; allow text expansion/wrapping in Russian and Ukrainian; verify plural forms via existing `L.Plural` helpers.
- Fix language inconsistency in AI prompt/errors (audit K3/J4) so the assistant's language behavior matches the app language or is explicitly disclosed.
- RTL layout is not currently supported; document this limitation until an RTL plan is approved.

### 11.6 Accessibility verification per phase

1. Automated/contrast check of new/changed tokens and states (Light, Dark, High Contrast).
2. Keyboard-only walkthrough of every changed page/dialog (tab order, focus visibility, activation, Escape, focus return).
3. Narrator/accessibility-tree spot check of headings, names, status announcements.
4. 200% text scaling and Compact width check.
5. Localization pass in en/ru/uk (no clipping/raw keys).
6. Record results in the docs/PR for the phase; do not claim accessibility compliance without this verification.

---

## 12. Incremental Redesign Roadmap

The visual redesign must follow functional stabilization (`docs/FEATURE_STABILITY_AUDIT.md`, especially Beta submission removal and small defect fixes) and proceed in small, reviewable, reversible changes. **No redesign code is written in this mission.** Each phase requires explicit approval, must preserve existing working functionality, and must keep all existing tests passing.

### Phase R0 — Foundations (tokens, theme, baseline)

**Goal:** Establish the Spruce foundation without changing page structures.

- Add semantic brushes for Dark/Light (and High Contrast mapping) with legacy aliases (`CardBackgroundBrush`, etc.).
- Add typography styles, spacing/radius resources, focus visual style; retain old style keys as aliases.
- Ensure theme startup restore works (`ThemeService.Load()` call during startup — from stabilization) and approve default theme policy (Dark first-run default vs System) and settings options.
- Remove legacy placeholder/stub styling only in coordination with stabilization (no duplicate work).
- **Exit criteria:** Release build 0 warnings/0 errors; all 124+ tests pass; theme switching and restart persistence verified manually; calculated/applied contrast verified in Dark/Light/High Contrast; no page behavior changed except agreed fixes.

### Phase R1 — Reference components and one low-risk page

**Goal:** Build and validate the component kit on a single reference page.

- Implement shared components needed for the first page: `PageHeader`, `AppCard`/`SectionCard`, `StatusBadge`, `CourseGlyph`, `MetaRow`, `NoticeBanner`, `EmptyState`, `LoadingState`, and spacing/typography styles.
- Apply to a low-risk reference page such as **Announcements** or **Courses** (recommended: Courses as a simple read-only card page, or Announcements to include materials/filter components). Do not mix in unrelated functionality changes.
- Add all new resource strings in en/ru/uk with key parity.
- **Exit criteria:** Reference page matches design system; existing behavior preserved; build/tests pass; Dark/Light/High Contrast visual check; keyboard/focus and screen-reader spot check; no new dependencies.

### Phase R2 — Shell, navigation and Welcome

**Goal:** Deliver the recognizable FreeTeachClass shell.

- Restyle `NavigationView` per §6: branded pane header, grouped sections (Workspace / Classroom / Tools), selected/hover/focus states, footer account chip + Settings, responsive expanded/compact rail.
- Add content `PageHeader` convention and `SyncStatusPill` placement; preserve all `PageKey` values and navigation/startup restore behavior; do not add nonfunctional search/notifications/avatar menus.
- Redesign `WelcomePage` with Spruce dark-first identity, clear Continue/Connect action, configuration hint and error states preserved.
- Verify compact/medium/expanded window widths and keyboard navigation for all destinations.
- **Exit criteria:** All destinations reachable; startup/restore/sign-in flow unchanged; PageLoader cancellation intact; keyboard/focus/screen-reader checks pass; build/tests pass.

### Phase R3 — Core workspace pages (one page per reviewable change)

**Goal:** Apply the design system consistently across P0 workflows, verifying each page before moving on.

Recommended order:

1. **Dashboard** — new workspace overview per §7; remove stub cards; real Needs attention/Today/stat tiles/shortcuts; loading/empty/error states; sync status; no new fake data.
2. **Assignments** — PageHeader + `FilterBar` + assignment cards + virtualized list + true-empty vs filtered-empty states + accessible status badges/due emphasis; preserve all filters/sorts/navigation.
3. **Assignment Detail** — Beta-compliant external primary action ("Open in Google Classroom" + caption + missing-link message), read-only status card/attachments, metadata/materials sections, Ask AI secondary, Back; no direct submission UI.
4. **Courses** — course cards with deterministic glyphs/accents and counts; keep informational (non-clickable) unless course navigation is separately approved/implemented.
5. **Announcements** — filter bar/cards/materials/linkified text/external link; consistent empty/loading/error states.
6. **Upcoming Lessons** — draft/confirmed cards, warnings, link/calendar actions, accessible edit `ContentDialog`; busy states for confirm/dismiss.
7. **Plan** — grouped chronological timeline/readable date headers (using real data/order), fixed in-app `OpenCommand`, secondary validated external link, overdue/empty states.

**Exit criteria per page:** build 0 warnings/0 errors; all existing tests pass plus any new pure tests; manual functional regression check on real/cached data; localization en/ru/uk; Dark/Light/High Contrast; keyboard/focus screen-reader spot check; no duplicate business logic or service changes beyond minimal approved additive helpers.

### Phase R4 — Settings and Assistant

1. **SettingsPage:** grouped sections (Account, Appearance, AI Provider, Data & Sync, About) using `SettingsRow`/`SettingsSection`; preserve theme, AI provider/model/base URL/key save-test-delete/status, Refresh data, Sign out, About. Add confirmation for sign-out only if approved. Keep code-behind handlers safe and consistent.
2. **AssistantPage:** chat-first layout per design tokens: provider/setup status, context banner with Clear, quick prompt chips, message surfaces, composer with Send/Cancel/busy states, empty state, privacy note; keep history in-memory only (no streaming/persistence claims); ensure clear user disclosure when assignment context is attached.
- **Exit criteria:** feature parity confirmed by manual checklist; live tests/error states verified as far as environment allows; accessibility/localization checks pass; build/tests pass.

### Phase R5 — Polish and release readiness (separate approvals)

- Optional P1 product enhancements only if separately approved and verified: global search/command palette, course-filtered navigation/deep links, notifications, calendar sync, AI streaming/provider verification, conversation persistence. Each requires its own design/technical review; do not add placeholder UI.
- Performance/virtualization tuning on large synthetic/live datasets; visual regression review.
- Branding/assets/package identity/version cleanup, MSIX publish/install verification, CI beta triggers/workload/package checks, docs updates (including stale docs and design system status).
- Final accessibility audit (Windows Accessibility Insights, Narrator, contrast, scaling, locales) and recorded results.

### Roadmap principles and risks

- One page/component per reviewable change; build and test after each; do not batch broad UI rewrites.
- Keep business logic in Domain/Application/Infrastructure; ViewModels present data; controls remain passive.
- Preserve all existing working features and shared submission/services infrastructure; Beta UI compliance (no direct submission) is a prerequisite for detail-page redesign.
- Keep localization key parity across en/ru/uk in every change.
- Do not add new UI frameworks, icon packages, fonts or dependencies without explicit approval.
- No Git repository metadata is being investigated per instruction; implementation planning should restore safe diff/rollback capability before broad changes.

---

## Approval Gate

- **No design system code or UI changes were made. Only `docs/FREETEACHCLASS_DESIGN_SYSTEM.md` (and `docs/FEATURE_STABILITY_AUDIT.md`) were created in this mission.**
- **No new dependencies, framework changes or project configuration changes are proposed.**
- **Decisions requested before implementation:**
  1. Approve the **Spruce** visual direction, palette, typography, spacing/radii and motifs (or request adjustments).
  2. Confirm dark-first default behavior for Beta: first-run default **Dark** while retaining **System/Light/Dark** options in Settings, or keep System as default initially.
  3. Confirm the grouped navigation labels/structure and whether the sidebar should keep exactly these destinations (no new pages yet).
  4. Approve the proposed logo/mark direction and plan for replacing placeholder app assets in the release-readiness phase.
  5. Confirm course cards remain non-interactive in the initial redesign until pre-filtered navigation/course detail is separately approved.
  6. Confirm sequence: functional stabilization first, then Phase R0 → R5 with explicit approval at each phase.
