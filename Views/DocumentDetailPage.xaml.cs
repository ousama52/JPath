using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class DocumentDetailPage : ContentPageBase
{
    public DocumentDetailPage(DocumentDetailViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
