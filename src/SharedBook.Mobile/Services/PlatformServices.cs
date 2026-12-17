using System.Reflection;
using System.Text.Json;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Services;

/// <summary>
/// L'adresse de l'API. En développement, elle tourne sur le PC, lancée par Aspire (http, port 5118).
/// L'émulateur Android voit le PC à l'adresse spéciale 10.0.2.2 ; l'app Windows, sur le PC lui-même, à localhost.
/// Un vrai téléphone ne voit pas le PC : on lui donne à la compilation l'adresse d'un tunnel vers l'API
/// (<c>-p:SharedBookApiUrl=https://…</c>, voir le README).
/// </summary>
internal static class ApiAddress
{
    public static Uri ForCurrentDevice() =>
        GivenAtBuild()
        ?? (DeviceInfo.Platform == DevicePlatform.Android
            ? new Uri("http://10.0.2.2:5118/")
            : new Uri("http://localhost:5118/"));

    /// <summary>L'adresse donnée à la compilation, rangée par le projet dans les métadonnées de l'assembly.</summary>
    private static Uri? GivenAtBuild()
    {
        var value = typeof(ApiAddress).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "SharedBookApiUrl")?.Value;

        // Une adresse de base doit finir par « / » : sinon, « auth/google » remplacerait son dernier segment.
        return Uri.TryCreate(value?.TrimEnd('/') + "/", UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps
            ? address
            : null;
    }
}

/// <summary>La navigation des view models, confiée au Shell de MAUI.</summary>
internal sealed class ShellNavigator : INavigator
{
    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null) =>
        parameters is null ? Shell.Current.GoToAsync(route) : Shell.Current.GoToAsync(route, parameters);

    // « .. » retire l'écran actuel de la pile avant d'ouvrir le suivant.
    public Task ReplaceWithAsync(string route, IDictionary<string, object>? parameters = null) =>
        GoToAsync($"../{route}", parameters);

    public Task GoBackAsync() => Shell.Current.GoToAsync("..");

    // « // » repart de la racine : la pile des écrans précédents est vidée.
    public Task ShowHomeAsync() => Shell.Current.GoToAsync($"//{Routes.Readings}");

    public Task ShowSignInAsync() => Shell.Current.GoToAsync($"//{Routes.SignIn}");
}

/// <summary>
/// La session, rangée dans le coffre-fort du système (Keychain sur iPhone, Keystore sur Android).
/// </summary>
internal sealed class SecureSessionStore : ISessionStore
{
    private const string Key = "sharedbook.session";

    // L'app Windows non empaquetée n'a pas accès au coffre-fort : la session y est seulement gardée en mémoire.
    private StoredSession? _fallback;

    public async Task<StoredSession?> LoadAsync()
    {
        try
        {
            var json = await SecureStorage.Default.GetAsync(Key);
            return json is null ? null : JsonSerializer.Deserialize<StoredSession>(json);
        }
        catch (Exception exception) when (exception is not JsonException)
        {
            return _fallback;
        }
    }

    public async Task SaveAsync(StoredSession session)
    {
        _fallback = session;
        try
        {
            await SecureStorage.Default.SetAsync(Key, JsonSerializer.Serialize(session));
        }
        catch (Exception exception) when (exception is not JsonException)
        {
            // Coffre-fort indisponible : la session reste en mémoire jusqu'à la fermeture de l'app.
        }
    }

    public Task ClearAsync()
    {
        _fallback = null;
        try
        {
            SecureStorage.Default.Remove(Key);
        }
        catch (Exception exception) when (exception is not JsonException)
        {
            // Rien à effacer si le coffre-fort est indisponible.
        }

        return Task.CompletedTask;
    }
}

/// <summary>Le partage de texte par les applications du téléphone (messages, WhatsApp…).</summary>
internal sealed class MauiShareService : IShareService
{
    public Task ShareTextAsync(string title, string text) =>
        Share.Default.RequestAsync(new ShareTextRequest { Title = title, Text = text });
}

/// <summary>Les boîtes de dialogue natives, affichées par la page visible.</summary>
internal sealed class MauiDialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);

    public Task AlertAsync(string title, string message, string close) =>
        Shell.Current.DisplayAlertAsync(title, message, close);
}
