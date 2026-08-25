using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class DeadlinesPage : ContentPageBase
{
    public DeadlinesPage(DeadlinesViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
