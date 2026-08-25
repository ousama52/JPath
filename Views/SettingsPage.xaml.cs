using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class SettingsPage : ContentPageBase
{
    public SettingsPage(SettingsViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
