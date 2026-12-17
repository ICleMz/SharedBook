using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Pages;

public partial class AddBookPage : ContentPage
{
    public AddBookPage(AddBookViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
