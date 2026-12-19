using FreeTeachClass.App.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace FreeTeachClass.App.Views;

public sealed partial class PlanPage : Page
{
    private readonly PageLoader _loader;

    public PlanViewModel ViewModel { get; }

    public PlanPage(PlanViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        _loader = new PageLoader(this, token => ViewModel.LoadAsync(token));
    }
}
