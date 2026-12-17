using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>
/// L'écran de connexion. En attendant les identifiants Google, on se connecte par simple nom
/// (connexion de développement) : Léa, Manon, Chloé et Hugo existent déjà dans les données de démonstration.
/// </summary>
public sealed partial class SignInViewModel(SessionManager session, INavigator navigator) : ViewModelBase
{
    public IReadOnlyList<string> DemoReaders { get; } = ["Léa", "Manon", "Chloé", "Hugo"];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInWithNameCommand))]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Déjà connecté lors d'un lancement précédent ? On passe directement à l'accueil.</summary>
    public async Task LoadAsync()
    {
        if (await session.HasSessionAsync())
        {
            await navigator.ShowHomeAsync();
        }
    }

    [RelayCommand]
    private Task SignInAsAsync(string name) => SignInAsync(name);

    [RelayCommand(CanExecute = nameof(CanSignInWithName))]
    private Task SignInWithNameAsync() => SignInAsync(Name);

    private bool CanSignInWithName() => !string.IsNullOrWhiteSpace(Name);

    private Task SignInAsync(string name) => RunAsync(async () =>
    {
        await session.SignInForDevelopmentAsync(name.Trim(), CancellationToken.None);
        await navigator.ShowHomeAsync();
    });
}
