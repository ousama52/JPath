using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class DocumentsPage : ContentPageBase
{
    public DocumentsPage(DocumentsViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
