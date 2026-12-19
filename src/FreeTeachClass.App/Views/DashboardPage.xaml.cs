using FreeTeachClass.App.Services;
using FreeTeachClass.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace FreeTeachClass.App.Views;

public sealed partial class DashboardPage : Page
{
    private readonly PageLoader _loader;

    public DashboardViewModel ViewModel { get; }

    public DashboardPage(DashboardViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        _loader = new PageLoader(this, token => ViewModel.LoadAsync(token));
    }

    private void OnOpenPlanClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) =>
        Navigate(PageKey.Plan);

    private void OnOpenAssistantClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) =>
        Navigate(PageKey.Assistant);

    private void OnOpenCoursesClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) =>
        Navigate(PageKey.Courses);

    private void Navigate(PageKey key) =>
        AppServices.Current.Provider.GetRequiredService<INavigator>().Navigate(key);
}
