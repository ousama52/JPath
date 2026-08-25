using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class HomePage : ContentPageBase
{
    public HomePage(HomeViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
