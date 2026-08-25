using JPN_Path.ViewModels;

namespace JPN_Path.Views;

public partial class ContactsPage : ContentPageBase
{
    public ContactsPage(ContactsViewModel viewModel)
        : base(viewModel)
    {
        InitializeComponent();
    }
}
