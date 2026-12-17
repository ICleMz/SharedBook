using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile;

public partial class App : Application
{
    private readonly AppShell _shell;

    public App(AppShell shell, SessionManager session, INavigator navigator)
    {
        InitializeComponent();
        _shell = shell;

        // La session se termine (déconnexion, ou refusée par l'API) : retour à l'écran de connexion.
        session.SessionEnded += (_, _) => MainThread.BeginInvokeOnMainThread(() => navigator.ShowSignInAsync());
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(_shell);
}
