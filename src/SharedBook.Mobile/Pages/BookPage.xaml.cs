using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Pages;

public partial class BookPage : ContentPage, IQueryAttributable
{
    private readonly BookViewModel _viewModel;

    public BookPage(BookViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <summary>Le Shell transmet les paramètres de navigation (le livre à afficher) ; le view model les lit.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.Receive(query);

    // Rechargé à chaque retour : après le moment magique, la progression a avancé.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    // Un vocal en cours d'écoute s'arrête quand on quitte l'écran.
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.Leave();
    }
}
