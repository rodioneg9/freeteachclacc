using FreeTeachClass.App.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace FreeTeachClass.App.Views;

public sealed partial class AnnouncementsPage : Page
{
    private readonly PageLoader _loader;

    public AnnouncementsViewModel ViewModel { get; }

    public AnnouncementsPage(AnnouncementsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        _loader = new PageLoader(this, token => ViewModel.LoadAsync(token));
    }
}
