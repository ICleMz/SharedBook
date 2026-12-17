using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;
using SharedBook.Mobile.Services;

namespace SharedBook.Mobile;

public partial class App : Application
{
    private readonly AppShell _shell;

    public App(AppShell shell, SessionManager session, INavigator navigator, ThemeService theme)
    {
        InitializeComponent();
        _shell = shell;

        // Le thème choisi la dernière fois (ou celui du téléphone), avant d'afficher le premier écran.
        theme.Initialize(this);

        // La session se termine (déconnexion, ou refusée par l'API) : retour à l'écran de connexion.
        session.SessionEnded += (_, _) => MainThread.BeginInvokeOnMainThread(() => navigator.ShowSignInAsync());
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(_shell);
}
