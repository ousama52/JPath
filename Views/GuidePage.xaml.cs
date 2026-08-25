using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class GuidePage : ContentPageBase
{
    public GuidePage(GuideViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
