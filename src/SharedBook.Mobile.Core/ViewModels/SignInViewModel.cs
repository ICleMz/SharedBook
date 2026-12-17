using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>
/// L'écran de connexion : avec Google, avec Apple (sur iPhone), et en développement par simple nom
/// (Léa, Manon, Chloé et Hugo existent déjà dans les données de démonstration).
/// </summary>
public sealed partial class SignInViewModel(SessionManager session, INavigator navigator, IExternalSignIn externalSignIn)
    : ViewModelBase
{
    public IReadOnlyList<string> DemoReaders { get; } = ["Léa", "Manon", "Chloé", "Hugo"];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInWithNameCommand))]
    public partial string Name { get; set; } = string.Empty;

    /// <summary>Google n'est proposé qu'une fois ses identifiants clients déclarés dans l'app.</summary>
    public bool IsGoogleAvailable => externalSignIn.IsAvailable(ExternalProvider.Google);

    /// <summary>« Se connecter avec Apple » n'existe que sur iPhone.</summary>
    public bool IsAppleAvailable => externalSignIn.IsAvailable(ExternalProvider.Apple);

    /// <summary>Déjà connecté lors d'un lancement précédent ? On passe directement à l'accueil.</summary>
    public async Task LoadAsync()
    {
        if (await session.HasSessionAsync())
        {
            await navigator.ShowHomeAsync();
        }
    }

    [RelayCommand]
    private Task SignInWithGoogleAsync() => SignInWithAsync(ExternalProvider.Google);

    [RelayCommand]
    private Task SignInWithAppleAsync() => SignInWithAsync(ExternalProvider.Apple);

    [RelayCommand]
    private Task SignInAsAsync(string name) => SignInForDevelopmentAsync(name);

    [RelayCommand(CanExecute = nameof(CanSignInWithName))]
    private Task SignInWithNameAsync() => SignInForDevelopmentAsync(Name);

    private bool CanSignInWithName() => !string.IsNullOrWhiteSpace(Name);

    /// <summary>
    /// Le fournisseur connecte la personne et remet un jeton ; l'API le vérifie et ouvre la session.
    /// Si la personne ferme la fenêtre du fournisseur, on reste simplement sur l'écran de connexion.
    /// </summary>
    private Task SignInWithAsync(ExternalProvider provider) => RunAsync(async () =>
    {
        var credential = await externalSignIn.SignInAsync(provider, CancellationToken.None);
        if (credential is null)
        {
            return;
        }

        await session.SignInWithAsync(provider, credential, CancellationToken.None);
        await navigator.ShowHomeAsync();
    });

    private Task SignInForDevelopmentAsync(string name) => RunAsync(async () =>
    {
        await session.SignInForDevelopmentAsync(name.Trim(), CancellationToken.None);
        await navigator.ShowHomeAsync();
    });
}
