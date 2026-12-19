using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FreeTeachClass.App.Services;
using FreeTeachClass.Domain.Entities;
using FreeTeachClass.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace FreeTeachClass.App.ViewModels;

/// <summary>One assignment entry on the "План" screen.</summary>
public sealed partial class PlanAssignmentItemViewModel : ObservableObject
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string CourseName { get; init; }
    public required DateTimeOffset DueAt { get; init; }
    public required string DueText { get; init; }
    public required bool IsOverdue { get; init; }
    public required Uri? ClassroomUri { get; init; }
    public required bool HasClassroomLink { get; init; }

    public string DueDisplayText => IsOverdue
        ? L.F("Plan_Overdue", DueText)
        : DueText;

    /// <summary>Opens the full assignment detail view.</summary>
    public ICommand? OpenCommand { get; set; }
}