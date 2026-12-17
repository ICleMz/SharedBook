using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Pages;

public partial class ReadingsPage : ContentPage
{
    private readonly ReadingsViewModel _viewModel;

    public ReadingsPage(ReadingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Rechargé à chaque retour sur l'onglet : la progression a pu changer entre-temps.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
