using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class PhrasesPage : ContentPageBase
{
    public PhrasesPage(PhrasesViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
