using FreeTeachClass.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;

namespace FreeTeachClass.App.Views;

/// <summary>Full view of one assignment: description, attachments, read-only submission status and the official Classroom link.</summary>
public sealed partial class AssignmentDetailPage : Page
{
    private readonly PageLoader _loader;

    public AssignmentDetailViewModel ViewModel { get; }

    public AssignmentDetailPage(AssignmentDetailViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        _loader = new PageLoader(this, token => ViewModel.LoadSubmissionAsync(token));
    }

    private async void OnOpenInClassroomClick(object sender, RoutedEventArgs e)
    {
        // Validate again at click time; ClassroomUri only returns the
        // allowlisted HTTPS link or null.
        if (ViewModel.ClassroomUri is not { } uri)
        {
            return;
        }

        await Launcher.LaunchUriAsync(uri);
    }
}
