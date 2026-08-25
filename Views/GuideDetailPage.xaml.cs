using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class GuideDetailPage : ContentPageBase
{
    public GuideDetailPage(GuideDetailViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
