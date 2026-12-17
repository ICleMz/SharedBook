using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Pages;

public partial class SignInPage : ContentPage
{
    private readonly SignInViewModel _viewModel;

    public SignInPage(SignInViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

#if DEBUG
        // La connexion par simple nom n'existe que pour développer : l'API ne l'ouvre qu'en environnement de développement.
        DevelopmentSignIn.IsVisible = true;
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        // Validé avec la touche Entrée du clavier, le champ garde le focus : le clavier resterait ouvert sur l'écran suivant.
        NameEntry.Unfocus();
    }
}
