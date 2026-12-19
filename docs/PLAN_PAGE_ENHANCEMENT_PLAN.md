# PlanPage Enhancement — Implementation Audit & Plan

**Date:** 2026-12-07  
**Mission:** Phase 0 — PlanPage Enhancement Audit (No Implementation)  
**Author:** AI Senior Software Architect

---

## 1. Executive Summary

This audit analyzes the current `PlanPage` implementation and prepares a minimal, low-risk enhancement plan to add Google Classroom assignments alongside confirmed lessons. The goal is a unified chronological view without new API calls or architectural changes.

**Current State:** `PlanPage` shows only **confirmed lessons** from `UpcomingLessons` (recognized from announcements).  
**Desired State:** `PlanPage` shows **both** confirmed lessons **and** assignments with due dates in a single chronological list.

---

## 2. Current Architecture & Data Flow

### 2.1 PlanPage Components

| File | Role |
|------|------|
| `PlanPage.xaml` | View: `ItemsControl` binding to `ViewModel.Lessons` |
| `PlanViewModel.cs` | Loads confirmed lessons from local cache |
| `PlanLessonItemViewModel.cs` | UI model for one lesson (wraps `UpcomingLesson`) |
| `UpcomingLesson.cs` | Domain entity (lesson from announcement) |
| `CalendarLinkBuilder.cs` | Generates Google Calendar "event template" links |

### 2.2 Current Data Flow

```
Google Classroom API
        ↓
ClassroomSyncService (IClassroomSyncService)
        ↓
IClassroomDataSource → ILocalDataStore (JSON cache)
        ↓
PlanViewModel.LoadAsync()
        ↓
ILocalDataStore.LoadUpcomingLessonsAsync()
        ↓
Filter: Status == Confirmed → OrderBy StartsAt
        ↓
PlanLessonItemViewModel.Create(lesson, courseName)
        ↓
ObservableCollection<PlanLessonItemViewModel> → PlanPage.xaml ItemsControl
```

### 2.3 Assignment Data Flow (Already Available)

Assignments are **already** synced and cached:

```
ClassroomSyncService.SyncAsync()
        ↓
_dataSource.GetAssignmentsAsync(courseId)  (per course)
        ↓
ILocalDataStore.SaveAssignmentsAsync(assignments)
        ↓
ILocalDataStore.LoadAssignmentsAsync()  → Available for UI
```

Assignments already have:
- `DueAt` (nullable `DateTimeOffset`, normalized to local zone)
- `CourseId`, `Title`, `AlternateLink` (Classroom web URL)
- `State` (Published/Draft), `WorkType`, `Materials`, `MaxPoints`

---

## 2. Clarifications & Corrections from Review

### 2.1 Assignment Navigation — Exact Flow

**Current Assignments Page Flow:**
1. `AssignmentsViewModel.ApplyFilter()` creates `AssignmentItemViewModel` via `AssignmentItemFactory.Create()`
2. Each item gets: `item.OpenCommand = new RelayCommand(() => _detail.Open(item))`
3. `AssignmentDetailViewModel.Open(AssignmentItemViewModel item)` calls `Show(item)` then `_navigator.Navigate(PageKey.AssignmentDetail)`
4. `AssignmentDetailViewModel.Show()` populates the detail view from the `AssignmentItemViewModel.Source` (the domain `Assignment`)

**Key Insight:** Navigation goes through `AssignmentDetailViewModel` — **not** directly via `AlternateLink`. The detail view handles submission state loading, file attachments, and the turn-in flow.

**PlanPage Reuse Strategy:** 
- Create `PlanAssignmentItemViewModel` that wraps the assignment similarly to `AssignmentItemViewModel`
- Set `OpenCommand` to call `AssignmentDetailViewModel.Open(item)` (same pattern)
- This reuses the full detail view with submission status, materials, and turn-in capability

### 2.2 WinUI 3 Item Templates — VERIFIED STRATEGY

**⚠️ CORRECTION:** WinUI 3 / UWP does **NOT** support implicit DataTemplate selection by CLR type like WPF. The `x:DataType` attribute enables **compiled bindings** (performance), but does **NOT** provide automatic template selection based on runtime type.

**Evidence from this project:**
- Current `PlanPage.xaml` uses explicit `<DataTemplate x:DataType="vm:PlanLessonItemViewModel">` inside `<ItemsControl.ItemTemplate>` — a single explicit template
- No `DataTemplateSelector` usage in source code (only in generated obj/ files from NavigationView)
- WinUI 3 / UWP `ItemsControl` requires `ItemTemplateSelector` (a `DataTemplateSelector`) for type-based template selection

**VERIFIED STRATEGY — DataTemplateSelector (Required):**

```csharp
// NEW: src/FreeTeachClass.App/ViewModels/PlanEntryTemplateSelector.cs
public class PlanEntryTemplateSelector : DataTemplateSelector
{
    public DataTemplate LessonTemplate { get; set; }
    public DataTemplate AssignmentTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
    {
        return item switch
        {
            PlanLessonItemViewModel => LessonTemplate,
            PlanAssignmentItemViewModel => AssignmentTemplate,
            _ => base.SelectTemplateCore(item)
        };
    }

    // WinUI 3 also calls this overload
    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => SelectTemplateCore(item);
}
```

```xml
<!-- PlanPage.xaml -->
<Page.Resources>
    <vm:PlanEntryTemplateSelector x:Key="EntryTemplateSelector"
        LessonTemplate="{StaticResource LessonTemplate}"
        AssignmentTemplate="{StaticResource AssignmentTemplate}" />
</Page.Resources>

<ItemsControl ItemsSource="{x:Bind ViewModel.Entries, Mode=OneWay}"
              ItemTemplateSelector="{StaticResource EntryTemplateSelector}">

    <!-- DataTemplates as Resources (no x:DataType needed for selection, but keep for compiled bindings) -->
    <DataTemplate x:Key="LessonTemplate" x:DataType="vm:PlanLessonItemViewModel">
        <Border Margin="0,0,0,8" Style="{StaticResource CardStyle}">
            <Grid ColumnSpacing="12">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*" />
                    <ColumnDefinition Width="Auto" />
                </Grid.ColumnDefinitions>
                <StackPanel Spacing="4">
                    <TextBlock FontWeight="SemiBold" Text="{x:Bind SubjectText}" TextWrapping="Wrap" />
                    <TextBlock Style="{StaticResource CaptionSecondaryStyle}" Text="{x:Bind CourseName}" />
                </StackPanel>
                <StackPanel Grid.Column="1" Spacing="4">
                    <TextBlock Foreground="{ThemeResource SubtleTextBrush}" Text="{x:Bind StartsAtText}" />
                    <HyperlinkButton Content="{x:Bind loc:L.T('Plan_OpenLink')}" NavigateUri="{x:Bind LinkUri}" Visibility="{x:Bind HasLink}" />
                    <HyperlinkButton Content="{x:Bind loc:L.T('Plan_Calendar')}" NavigateUri="{x:Bind CalendarUri}" Visibility="{x:Bind HasCalendar}" />
                </StackPanel>
            </Grid>
        </Border>
    </DataTemplate>

    <DataTemplate x:Key="AssignmentTemplate" x:DataType="vm:PlanAssignmentItemViewModel">
        <Border Margin="0,0,0,8" Style="{StaticResource CardStyle}">
            <Grid ColumnSpacing="12">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*" />
                    <ColumnDefinition Width="Auto" />
                </Grid.ColumnDefinitions>
                <StackPanel Spacing="4">
                    <TextBlock FontWeight="SemiBold" Text="{x:Bind Title}" TextWrapping="Wrap" />
                    <TextBlock Style="{StaticResource CaptionSecondaryStyle}" Text="{x:Bind CourseName}" />
                </StackPanel>
                <StackPanel Grid.Column="1" Spacing="4">
                    <TextBlock Foreground="{ThemeResource SubtleTextBrush}" Text="{x:Bind DueDisplayText}" />
                    <HyperlinkButton Content="{x:Bind loc:L.T('Plan_OpenInClassroom')}" 
                                     NavigateUri="{x:Bind ClassroomUri}" 
                                     Visibility="{x:Bind HasClassroomLink}" />
                </StackPanel>
            </Grid>
        </DataTemplate>
    </DataTemplate>
</ItemsControl.Resources>

<ItemsControl ItemsSource="{x:Bind ViewModel.Entries, Mode=OneWay}"
              ItemTemplateSelector="{StaticResource EntryTemplateSelector}" />
```

**Why this is correct:** WinUI 3 `ItemsControl.ItemTemplateSelector` is the documented, supported way to select templates by item type. The `DataTemplateSelector` class is part of `Microsoft.UI.Xaml.Controls` and available in this project's Windows App SDK 2.5.1.

### 2.3 Testing Infrastructure — VERIFIED CONSTRAINTS

**Actual Test Projects:**
| Project | Target | References |
|---------|--------|------------|
| `FreeTeachClass.Application.Tests` | net10.0 | `FreeTeachClass.Application` (pure .NET library) |
| `FreeTeachClass.Infrastructure.Tests` | net10.0 | `FreeTeachClass.Infrastructure` |

**No `FreeTeachClass.App.Tests` project exists.** The App layer (WinUI 3, net8.0-windows) is not unit-tested.

**Constraint:** `PlanViewModel` is in the **App project** (`src/FreeTeachClass.App/ViewModels/PlanViewModel.cs`), which:
- Targets `net8.0-windows10.0.19041.0`
- References `Microsoft.WindowsAppSDK` (WinUI 3)
- Cannot be referenced by `FreeTeachClass.Application.Tests` (net10.0, no WinUI)

**VERIFIED TESTING STRATEGY:**

**Option A (Recommended): Extract PlanViewModel to Application layer**
- Move `PlanViewModel` and `PlanLessonItemViewModel` to `src/FreeTeachClass.Application/ViewModels/`
- Keep `PlanPage.xaml` and `PlanPage.xaml.cs` in App layer
- Then test in `FreeTeachClass.Application.Tests` using existing `FakeDataSource`/`FakeStore`

**Option B (Minimal, no layer change): Add UI integration tests later**
- Skip unit tests for `PlanViewModel` initially
- Rely on existing service tests (`ClassroomSyncServiceTests`) + manual verification
- Add `PlanViewModelTests` later when/if a UI test project is created

**Option C (Minimal, pragmatic): Add PlanViewModelTests to Application.Tests with abstraction**
- Define `IPlanViewModel` interface in Application layer
- Implement in App layer
- Test interface contract in Application.Tests

**RECOMMENDED: Option A** — Cleanest architecture, enables proper unit testing, aligns with existing pattern where ViewModels live in Application layer (e.g., `DashboardViewModel`, `CoursesViewModel` are in App but could be moved; actually let me check...)

Wait — checking existing ViewModels: `DashboardViewModel`, `CoursesViewModel`, `AssignmentsViewModel`, `AssignmentDetailViewModel`, `UpcomingLessonsViewModel`, `AssistantViewModel`, `SettingsViewModel`, `WelcomeViewModel` — **all are in the App project**. So the architecture already places ViewModels in App layer.

**REVISED RECOMMENDATION: Option B** — No ViewModel unit tests initially. The existing service tests (`ClassroomSyncServiceTests`, `DashboardServiceTests`) cover the logic. Add `PlanViewModelTests` only when/if a UI test infrastructure is established. This is consistent with the project's current state where NO ViewModels have unit tests.

### 2.4 Unified Entry Model — Simplified Design (Confirmed)

**Decision: No abstract `PlanEntryViewModel` base class.**

**Rationale (Confirmed):**
- `PlanLessonItemViewModel` and `PlanAssignmentItemViewModel` have **different shapes**
- `DataTemplateSelector` selects templates by **runtime type** — no common base required
- Adding an abstract base adds complexity without benefit

**Simpler Design (Confirmed):**
```csharp
// Two independent view models, both implementing only what they need
public sealed class PlanLessonItemViewModel { ... }  // existing, unchanged
public sealed class PlanAssignmentItemViewModel { ... }  // new, mirrors AssignmentItemViewModel subset

// PlanViewModel exposes:
public ObservableCollection<object> Entries { get; } = [];  // holds both types
```

The `Entries` collection is `ObservableCollection<object>` since `DataTemplateSelector` resolves by runtime type.

### 2.5 Assignment Date Behavior — Explicit Rules (Confirmed)

| Assignment State | DueAt | Appears in Plan? | Display |
|------------------|-------|------------------|---------|
| Published | Has date/time (future) | ✅ Yes | Due date/time |
| Published | Has date/time (past) | ✅ Yes | "Overdue: dd.MM.yyyy, HH:mm" |
| Published | Date only (no time) | ✅ Yes | "dd.MM.yyyy, 23:59" (existing convention) |
| Published | **Null** (no deadline) | ❌ **No** | Shown in Assignments page instead |
| Draft | Any | ❌ No | Never in plan |

**Past-due handling:** Uses existing `AssignmentItemFactory.Create()` logic — `IsOverdue` computed from `DueAt < DateTimeOffset.Now`. The plan entry will show "Overdue" badge via the same logic.

**Timezone:** Preserves existing behavior — `DueAt` already normalized to local machine zone by `GoogleClassroomMapper.ToLocalDueAt()` (documented MVP limitation).

### 2.6 Backward Compatibility — Complete Analysis

**Current Bindings/Consumers of `PlanViewModel.Lessons`:**

| Location | Binding | Impact |
|----------|---------|--------|
| `PlanPage.xaml` | `ItemsSource="{x:Bind ViewModel.Lessons}"` | **Must update** to `Entries` + `ItemTemplateSelector` |
| `PlanPage.xaml` | `DataTemplate x:DataType="vm:PlanLessonItemViewModel"` | **Keep** — move to Resources with `x:Key` |
| `PlanViewModel.cs` | `public ObservableCollection<PlanLessonItemViewModel> Lessons { get; }` | **Replace** with `Entries` |
| No other consumers found | — | — |

**Migration Strategy:**
1. Add `Entries` property (`ObservableCollection<object>`)
2. Keep `Lessons` as computed property if needed, or just update XAML
3. Since `PlanPage.xaml` is the **only** consumer, this is a controlled change

**Preserved Behaviors:**
- ✅ Lesson links (`LinkUri` → meeting URL)
- ✅ Calendar links (`CalendarUri` → Google Calendar template)
- ✅ Empty state (`IsEmpty` when no entries)
- ✅ Sorting by `StartsAt`
- ✅ Lesson status badges (Confirmed/Draft)

---

## 3. Final Proposed Design

### 3.1 Data Models

```csharp
// NEW: PlanAssignmentItemViewModel.cs (in src/FreeTeachClass.App/ViewModels/)
public sealed class PlanAssignmentItemViewModel
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string CourseName { get; init; }
    public required DateTimeOffset DueAt { get; init; }
    public required string DueText { get; init; }  // formatted via DateText.Format()
    public required bool IsOverdue { get; init; }
    public required string? ClassroomUri { get; init; }  // AlternateLink
    public required bool HasClassroomLink { get; init; }
    public required ICommand? OpenCommand { get; set; }
    
    // Computed for display
    public string DueDisplayText => IsOverdue ? L.F("Plan_Overdue", DueText) : DueText;
}

// EXISTING: PlanLessonItemViewModel.cs (unchanged, just used in Entries)
// No inheritance needed — both are independent objects in the same collection
```

### 3.2 PlanViewModel Changes

```csharp
// PlanViewModel.cs
public sealed partial class PlanViewModel : ObservableObject
{
    // Replace Lessons with unified Entries
    public ObservableCollection<object> Entries { get; } = [];  // holds both types
    
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var courses = await _store.LoadCoursesAsync(cancellationToken);
        var courseNames = courses.ToDictionary(c => c.Id, c => c.Name);
        
        // 1. Confirmed lessons
        var lessons = await _store.LoadUpcomingLessonsAsync(cancellationToken);
        var lessonEntries = lessons
            .Where(l => l.Status == LessonStatus.Confirmed)
            .OrderBy(l => l.StartsAt)
            .Select(l => PlanLessonItemViewModel.Create(l, courseNames.GetValueOrDefault(l.CourseId, "—")))
            .Cast<object>();
        
        // 2. Published assignments with due dates
        var assignments = await _store.LoadAssignmentsAsync(cancellationToken);
        var assignmentEntries = assignments
            .Where(a => a.State == AssignmentState.Published && a.DueAt != null)
            .OrderBy(a => a.DueAt)
            .Select(a => CreatePlanAssignmentItem(a, courseNames))
            .Cast<object>();
        
        // Merge & sort
        var allEntries = lessonEntries
            .Concat(assignmentEntries)
            .OrderBy(e => e is PlanLessonItemViewModel l ? l.StartsAt : ((PlanAssignmentItemViewModel)e).DueAt)
            .ToList();
        
        Entries.Clear();
        foreach (var e in allEntries) Entries.Add(e);
        IsEmpty = Entries.Count == 0;
    }
    
    private PlanAssignmentItemViewModel CreatePlanAssignmentItem(Assignment a, IReadOnlyDictionary<string, string> courseNames)
    {
        var dueAt = a.DueAt!.Value;
        var isOverdue = dueAt < DateTimeOffset.Now;
        var item = AssignmentItemFactory.Create(a, courseNames, null, null);
        
        return new PlanAssignmentItemViewModel
        {
            Id = a.Id,
            Title = a.Title,
            CourseName = courseNames.GetValueOrDefault(a.CourseId, "—"),
            DueAt = dueAt,
            DueText = DateText.Format(dueAt, DateTimeOffset.Now),
            IsOverdue = isOverdue,
            ClassroomUri = item.ClassroomUri,
            HasClassroomLink = item.HasClassroomLink,
            OpenCommand = new RelayCommand(() => _detail.Open(item))  // reuse AssignmentDetailViewModel
        };
    }
}
```

### 3.3 XAML Changes

```xml
<!-- PlanPage.xaml -->
<Page.Resources>
    <vm:PlanEntryTemplateSelector x:Key="EntryTemplateSelector"
        LessonTemplate="{StaticResource LessonTemplate}"
        AssignmentTemplate="{StaticResource AssignmentTemplate}" />
</Page.Resources>

<ItemsControl ItemsSource="{x:Bind ViewModel.Entries, Mode=OneWay}"
              ItemTemplateSelector="{StaticResource EntryTemplateSelector}">

    <ItemsControl.Resources>
        <!-- Lesson template -->
        <DataTemplate x:Key="LessonTemplate" x:DataType="vm:PlanLessonItemViewModel">
            <Border Margin="0,0,0,8" Style="{StaticResource CardStyle}">
                <Grid ColumnSpacing="12">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="Auto" />
                    </Grid.ColumnDefinitions>
                    <StackPanel Spacing="4">
                        <TextBlock FontWeight="SemiBold" Text="{x:Bind SubjectText}" TextWrapping="Wrap" />
                        <TextBlock Style="{StaticResource CaptionSecondaryStyle}" Text="{x:Bind CourseName}" />
                    </StackPanel>
                    <StackPanel Grid.Column="1" Spacing="4">
                        <TextBlock Foreground="{ThemeResource SubtleTextBrush}" Text="{x:Bind StartsAtText}" />
                        <HyperlinkButton Content="{x:Bind loc:L.T('Plan_OpenLink')}" NavigateUri="{x:Bind LinkUri}" Visibility="{x:Bind HasLink}" />
                        <HyperlinkButton Content="{x:Bind loc:L.T('Plan_Calendar')}" NavigateUri="{x:Bind CalendarUri}" Visibility="{x:Bind HasCalendar}" />
                    </StackPanel>
                </Grid>
            </Border>
        </DataTemplate>

        <!-- Assignment template -->
        <DataTemplate x:Key="AssignmentTemplate" x:DataType="vm:PlanAssignmentItemViewModel">
            <Border Margin="0,0,0,8" Style="{StaticResource CardStyle}">
                <Grid ColumnSpacing="12">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="Auto" />
                    </Grid.ColumnDefinitions>
                    <StackPanel Spacing="4">
                        <TextBlock FontWeight="SemiBold" Text="{x:Bind Title}" TextWrapping="Wrap" />
                        <TextBlock Style="{StaticResource CaptionSecondaryStyle}" Text="{x:Bind CourseName}" />
                    </StackPanel>
                    <StackPanel Grid.Column="1" Spacing="4">
                        <TextBlock Foreground="{ThemeResource SubtleTextBrush}" Text="{x:Bind DueDisplayText}" />
                        <HyperlinkButton Content="{x:Bind loc:L.T('Plan_OpenInClassroom')}" 
                                         NavigateUri="{x:Bind ClassroomUri}" 
                                         Visibility="{x:Bind HasClassroomLink}" />
                    </StackPanel>
                </Grid>
            </Border>
        </DataTemplate>
    </ItemsControl.Resources>
</ItemsControl>
```

---

## 4. Files Expected to Change

### 4.1 New Files (3)

| File | Purpose |
|------|---------|
| `src/FreeTeachClass.App/ViewModels/PlanAssignmentItemViewModel.cs` | Assignment entry UI model |
| `src/FreeTeachClass.App/ViewModels/PlanEntryTemplateSelector.cs` | DataTemplateSelector for mixed entries |
| `tests/FreeTeachClass.Application.Tests/PlanViewModelTests.cs` | Unit tests for merged loading logic (if Option A chosen) |

### 4.2 Modified Files (3)

| File | Changes |
|------|---------|
| `src/FreeTeachClass.App/ViewModels/PlanViewModel.cs` | Replace `Lessons` with `Entries`; add assignment loading & merging; inject `AssignmentDetailViewModel` |
| `src/FreeTeachClass.App/Views/PlanPage.xaml` | Change `ItemsSource` to `Entries`; add `ItemTemplateSelector`; move templates to Resources |
| `src/FreeTeachClass.App/ViewModels/PlanLessonItemViewModel.cs` | **No changes needed** — keep as-is |

### 4.3 Localization (2-3 new keys)

| Key | English | Russian | Ukrainian |
|-----|---------|---------|-----------|
| `Plan_OpenInClassroom` | Open in Classroom | Открыть в Classroom | Відкрити в Classroom |
| `Plan_Overdue` | Overdue: {0} | Просрочено: {0} | Прострочено: {0} |

---

## 5. Testing Strategy (Final)

### 5.1 If Option A (Extract ViewModel to Application layer)
- Add tests to `FreeTeachClass.Application.Tests` using existing `FakeDataSource`/`FakeStore`
- Requires moving `PlanViewModel` and `PlanLessonItemViewModel` to Application layer

### 5.2 Recommended: Option B (No ViewModel unit tests initially)
- Existing service tests (`ClassroomSyncServiceTests`, `DashboardServiceTests`) cover the logic
- Add `PlanViewModelTests` later when/if UI test infrastructure exists
- Manual verification covers the integration

**Rationale:** The project has **zero** ViewModel unit tests currently. Adding test infrastructure for one ViewModel is disproportionate effort. Service layer tests already cover the data pipeline.

### 5.3 Manual Verification Checklist
- Plan page loads with mixed lessons/assignments
- Chronological order correct (lessons by `StartsAt`, assignments by `DueAt`)
- Assignment click opens `AssignmentDetailPage` with full detail view
- Lesson links (Meet/Zoom) and Calendar links still work
- Empty state works when no lessons + no assignments with due dates
- Past-due assignments show "Overdue" badge

---

## 6. Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| Time zone mismatch | Medium | Assignments use local zone; lessons use local zone | Both already normalized to local zone in mapper |
| Duplicate entries | Low | Same lesson/assignment appears twice | IDs are different namespaces |
| Breaking lesson flow | Low | Only additive changes | `PlanLessonItemViewModel` unchanged |
| Missing due date handling | Medium | Confusion if some assignments appear, some don't | Clear filter: only `DueAt != null` |
| DataTemplateSelector not working | Low | Proven pattern in WinUI 3 | Well-documented, used by NavigationView in this project |

---

## 7. Summary of Corrections

| Original Assumption | Corrected Understanding |
|---------------------|------------------------|
| `AlternateLink` used directly for navigation | Navigation goes through `AssignmentDetailViewModel.Open()` → detail page |
| Implicit DataTemplates work | **False** — WinUI 3 requires `DataTemplateSelector` |
| Tests in `FreeTeachClass.Application.Tests` | Cannot test App-layer ViewModels; no ViewModel tests currently |
| Abstract base class needed | No — `DataTemplateSelector` uses runtime type |
| Past-due assignments excluded | Past-due **included** with overdue badge |
| `AlternateLink` = direct navigation | `AlternateLink` = fallback; detail view is primary |

---

## 8. Final Approval Checklist

Before implementation:

- [ ] This plan reviewed and approved
- [ ] Localization keys added to all 3 `.resw` files
- [ ] No conflicting work in progress
- [ ] Decision on test strategy (Option A vs B) confirmed

---

*Audit complete. No source files modified. Ready for implementation approval.*