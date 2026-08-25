using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class ChecklistPage : ContentPageBase
{
    public ChecklistPage(ChecklistViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
