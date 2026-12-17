using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Pages;

public partial class ReactPage : ContentPage, IQueryAttributable
{
    private readonly ReactViewModel _viewModel;
    private bool _loaded;

    public ReactPage(ReactViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.Receive(query);

    // Chargé une seule fois : revenir sur l'écran (après avoir fermé le clavier, par exemple) ne doit pas effacer le brouillon.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_loaded)
        {
            _loaded = true;
            await _viewModel.LoadAsync();
        }
    }

    // On quitte l'écran : le micro et l'écoute s'arrêtent, et un vocal non publié est effacé.
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.LeaveAsync();
    }
}
