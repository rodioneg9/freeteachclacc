using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FreeTeachClass.App.ViewModels;

/// <summary>
/// Selects the appropriate DataTemplate for a plan entry (lesson or assignment).
/// </summary>
public sealed class PlanEntryTemplateSelector : DataTemplateSelector
{
    public DataTemplate? LessonTemplate { get; set; }
    public DataTemplate? AssignmentTemplate { get; set; }

    protected override DataTemplate SelectTemplateCore(object item)
    {
        return item switch
        {
            PlanLessonItemViewModel => LessonTemplate ?? base.SelectTemplateCore(item),
            PlanAssignmentItemViewModel => AssignmentTemplate ?? base.SelectTemplateCore(item),
            _ => base.SelectTemplateCore(item)
        };
    }

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        => SelectTemplateCore(item);
}