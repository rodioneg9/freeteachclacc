using FreeTeachClass.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FreeTeachClass.App.Views;

public sealed partial class UpcomingLessonsPage : Page
{
    private readonly PageLoader _loader;
    private UpcomingLessonItemViewModel? _editingItem;

    public UpcomingLessonsViewModel ViewModel { get; }

    public UpcomingLessonsPage(UpcomingLessonsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        _loader = new PageLoader(this, token => ViewModel.LoadAsync(token));

        ViewModel.EditRequested += OnEditRequested;
        Unloaded += (_, _) => ViewModel.EditRequested -= OnEditRequested;
    }

    private void OnEditRequested(UpcomingLessonItemViewModel item)
    {
        _editingItem = item;

        var local = item.Source.StartsAt.ToLocalTime();
        EditSubjectBox.Text = item.Source.Subject ?? string.Empty;
        EditDatePicker.Date = new DateTimeOffset(local.Year, local.Month, local.Day, 0, 0, 0, 0, local.Offset);
        EditTimePicker.SelectedTime = local.TimeOfDay;
        EditUrlBox.Text = item.Source.Url ?? string.Empty;

        _ = EditDialog.ShowAsync();
    }

    private void OnEditDialogPrimaryClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (_editingItem is null)
        {
            args.Cancel = true;
            return;
        }

        var subject = EditSubjectBox.Text.Trim();
        var url = EditUrlBox.Text.Trim();
        var dateOffset = EditDatePicker.Date;
        var time = EditTimePicker.SelectedTime ?? TimeSpan.Zero;

        if (subject.Length == 0)
        {
            args.Cancel = true;
            return;
        }

        if (url.Length > 0
            && (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
        {
            args.Cancel = true;
            return;
        }

        var date = new DateOnly(dateOffset.Year, dateOffset.Month, dateOffset.Day);
        var timeOnly = new TimeOnly(time.Hours, time.Minutes);

        var deferred = args.GetDeferral();
        _ = ApplyEditThenCompleteAsync(_editingItem, subject, date, timeOnly, url.Length == 0 ? null : url, deferred);
    }

    private async Task ApplyEditThenCompleteAsync(
        UpcomingLessonItemViewModel item,
        string subject,
        DateOnly date,
        TimeOnly time,
        string? url,
        ContentDialogButtonClickDeferral deferral)
    {
        try
        {
            await ViewModel.ApplyEditAsync(item, subject, date, time, url).ConfigureAwait(true);
        }
        finally
        {
            deferral.Complete();
        }
    }
}
