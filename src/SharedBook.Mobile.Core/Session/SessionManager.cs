using System.Net;
using SharedBook.Contracts.Authentication;
using SharedBook.Mobile.Core.Api;

namespace SharedBook.Mobile.Core.Session;

/// <summary>
/// Tient la session de l'utilisateur : la connexion, le renouvellement des jetons, la déconnexion.
/// Il n'y en a qu'un pour toute l'app.
/// </summary>
public sealed class SessionManager(IAuthApiClient authApi, ISessionStore store, TimeProvider timeProvider) : IDisposable
{
    /// <summary>On renouvelle le jeton d'accès un peu avant son expiration, pour qu'aucune requête ne parte avec un jeton périmé.</summary>
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);

    // Un seul renouvellement à la fois : l'API ferme la session si le même jeton de rafraîchissement sert deux fois.
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    private StoredSession? _session;
    private bool _loaded;

    /// <summary>La session vient de se terminer (déconnexion, ou session refusée par l'API) : il faut se reconnecter.</summary>
    public event EventHandler? SessionEnded;

    public async Task<bool> HasSessionAsync()
    {
        await EnsureLoadedAsync();
        return _session is not null;
    }

    public async Task SignInForDevelopmentAsync(string displayName, CancellationToken cancellationToken) =>
        await SaveAsync(await authApi.SignInForDevelopmentAsync(displayName, cancellationToken));

    /// <summary>Présente à l'API le jeton que Google ou Apple a remis à l'app, et garde les jetons de l'API.</summary>
    public async Task SignInWithAsync(ExternalProvider provider, ExternalCredential credential, CancellationToken cancellationToken) =>
        await SaveAsync(provider switch
        {
            ExternalProvider.Apple => await authApi.SignInWithAppleAsync(credential.IdToken, credential.DisplayName, cancellationToken),
            _ => await authApi.SignInWithGoogleAsync(credential.IdToken, cancellationToken),
        });

    /// <summary>Le jeton d'accès à joindre aux requêtes, renouvelé s'il expire bientôt ; null si personne n'est connecté.</summary>
    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await EnsureLoadedAsync();
        if (_session is null || !ExpiresSoon(_session))
        {
            return _session?.AccessToken;
        }

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            // Pendant qu'on attendait, un autre appel a peut-être déjà renouvelé le jeton.
            if (_session is null || !ExpiresSoon(_session))
            {
                return _session?.AccessToken;
            }

            var tokens = await authApi.RefreshAsync(_session.RefreshToken, cancellationToken);
            await SaveAsync(tokens);
            return _session.AccessToken;
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            await EndAsync();
            return null;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        await EnsureLoadedAsync();
        if (_session is not null)
        {
            try
            {
                await authApi.SignOutAsync(_session.RefreshToken, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or ApiException)
            {
                // Hors ligne ? La session expirera d'elle-même côté serveur ; on oublie quand même les jetons ici.
            }
        }

        await EndAsync();
    }

    /// <summary>Oublie la session et prévient l'app, qui revient à l'écran de connexion.</summary>
    public async Task EndAsync()
    {
        _session = null;
        _loaded = true;
        await store.ClearAsync();
        SessionEnded?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => _refreshLock.Dispose();

    private bool ExpiresSoon(StoredSession session) =>
        timeProvider.GetUtcNow() >= session.AccessTokenExpiresAt - RefreshMargin;

    private async Task EnsureLoadedAsync()
    {
        if (!_loaded)
        {
            _session = await store.LoadAsync();
            _loaded = true;
        }
    }

    private async Task SaveAsync(AuthTokensResponse tokens)
    {
        _session = new StoredSession(tokens.AccessToken, tokens.AccessTokenExpiresAt, tokens.RefreshToken);
        _loaded = true;
        await store.SaveAsync(_session);
    }
}
