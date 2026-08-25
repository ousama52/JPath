using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class OnboardingPage : ContentPageBase
{
    public OnboardingPage(OnboardingViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
