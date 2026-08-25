using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class EmergencyPage : ContentPageBase
{
    public EmergencyPage(EmergencyViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
