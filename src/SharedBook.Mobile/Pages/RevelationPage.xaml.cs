using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Pages;

public partial class RevelationPage : ContentPage, IQueryAttributable
{
    private readonly RevelationViewModel _viewModel;

    public RevelationPage(RevelationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.Receive(query);

    // Rechargé au retour de « Réagir » : la nouvelle réaction rejoint celles des amis.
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
