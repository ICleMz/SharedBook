using Microsoft.Extensions.Logging;
using Plugin.Maui.Audio;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Appearance;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;
using SharedBook.Mobile.Core.ViewModels;
using SharedBook.Mobile.Core.Voices;
using SharedBook.Mobile.Pages;
using SharedBook.Mobile.Services;

namespace SharedBook.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        AddServices(builder.Services);
        AddScreens(builder.Services);
        RemoveFieldUnderlines();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void AddServices(IServiceCollection services)
    {
        var apiAddress = ApiAddress.ForCurrentDevice();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISessionStore, SecureSessionStore>();
        services.AddSingleton<INavigator, ShellNavigator>();
        services.AddSingleton<IShareService, MauiShareService>();
        services.AddSingleton<IDialogService, MauiDialogService>();
        services.AddSingleton<IExternalSignIn, ExternalSignIn>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<IThemeService>(provider => provider.GetRequiredService<ThemeService>());

        // Sur mobile, un HttpClient par adresse, gardé toute la vie de l'app, est la bonne pratique.
        // Les routes de connexion n'ont pas besoin de jeton : elles ont leur propre client, sans AuthenticationHandler.
        services.AddSingleton<IAuthApiClient>(_ => new AuthApiClient(new HttpClient { BaseAddress = apiAddress }));
        services.AddSingleton<SessionManager>();
        services.AddSingleton<IApiClient>(provider =>
        {
            var handler = new AuthenticationHandler(provider.GetRequiredService<SessionManager>())
            {
                InnerHandler = new HttpClientHandler(),
            };
            return new ApiClient(new HttpClient(handler) { BaseAddress = apiAddress });
        });

        // Les vocaux : le micro et le haut-parleur (Plugin.Maui.Audio), un seul lecteur pour toute l'app
        // (un vocal à la fois), et la file d'attente qui garde les vocaux tant qu'ils ne sont pas partis.
        services.AddSingleton(AudioManager.Current);
        services.AddSingleton<IVoiceRecorder, MauiVoiceRecorder>();
        services.AddSingleton<IAudioOutput, MauiAudioOutput>();
        services.AddSingleton<IAppFolders, MauiAppFolders>();
        services.AddSingleton<VoicePlayer>();
        services.AddSingleton<IVoiceOutbox, VoiceOutbox>();
        services.AddSingleton<VoiceOutboxSender>();
    }

    /// <summary>
    /// Android souligne les champs de saisie. Les nôtres sont déjà dans un cadre arrondi (le style « Field ») :
    /// on retire le trait, une fois pour toute l'app, en ajustant le contrôle natif.
    /// </summary>
    private static void RemoveFieldUnderlines()
    {
#if ANDROID
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
            handler.PlatformView.BackgroundTintList =
                Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent));
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
            handler.PlatformView.BackgroundTintList =
                Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent));
#endif
    }

    private static void AddScreens(IServiceCollection services)
    {
        services.AddSingleton<AppShell>();

        // Un view model neuf à chaque ouverture d'écran : il recharge ses données.
        services.AddTransient<SignInViewModel>();
        services.AddTransient<ReadingsViewModel>();
        services.AddTransient<BookViewModel>();
        services.AddTransient<RevelationViewModel>();
        services.AddTransient<ReactViewModel>();
        services.AddTransient<AddBookViewModel>();
        services.AddTransient<FriendsViewModel>();
        services.AddTransient<ProfileViewModel>();

        services.AddTransient<SignInPage>();
        services.AddTransient<ReadingsPage>();
        services.AddTransient<BookPage>();
        services.AddTransient<RevelationPage>();
        services.AddTransient<ReactPage>();
        services.AddTransient<AddBookPage>();
        services.AddTransient<FriendsPage>();
        services.AddTransient<ProfilePage>();
    }
}
