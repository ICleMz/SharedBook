using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;
using SharedBook.Mobile.Services;

namespace SharedBook.Mobile;

public partial class App : Application
{
    private readonly AppShell _shell;
    private readonly VoiceOutboxSender _voiceOutbox;

    public App(AppShell shell, SessionManager session, INavigator navigator, ThemeService theme, VoiceOutboxSender voiceOutbox)
    {
        InitializeComponent();
        _shell = shell;
        _voiceOutbox = voiceOutbox;

        // Le thème choisi la dernière fois (ou celui du téléphone), avant d'afficher le premier écran.
        theme.Initialize(this);

        // La session se termine (déconnexion, ou refusée par l'API) : retour à l'écran de connexion.
        session.SessionEnded += (_, _) => MainThread.BeginInvokeOnMainThread(() => navigator.ShowSignInAsync());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_shell);

        // Les vocaux en attente partent à l'ouverture de l'app, au retour dans l'app, et au retour du réseau.
        _voiceOutbox.Start(window);
        return window;
    }
}
