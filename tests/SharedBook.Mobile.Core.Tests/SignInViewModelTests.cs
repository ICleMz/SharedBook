using SharedBook.Mobile.Core.Session;
using SharedBook.Mobile.Core.ViewModels;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

public sealed class SignInViewModelTests
{
    private readonly FakeAuthApi _authApi = new(TimeProvider.System);
    private readonly InMemorySessionStore _store = new();
    private readonly FakeNavigator _navigator = new();
    private readonly FakeExternalSignIn _externalSignIn = new();
    private readonly SignInViewModel _viewModel;

    public SignInViewModelTests()
    {
        var session = new SessionManager(_authApi, _store, TimeProvider.System);
        _viewModel = new SignInViewModel(session, _navigator, _externalSignIn);
    }

    [Fact]
    public async Task SignInWithGoogle_PresentsGooglesTokenToTheApi_ThenShowsHome()
    {
        _externalSignIn.Credential = new ExternalCredential("google-id-token", "Léa Martin");

        await _viewModel.SignInWithGoogleCommand.ExecuteAsync(null);

        // Google met déjà le nom dans son jeton : l'API le lit là, l'app n'a rien à transmettre.
        Assert.Equal(("google", "google-id-token", (string?)null), Assert.Single(_authApi.SignIns));
        Assert.NotNull(_store.Session);
        Assert.Equal(["home"], _navigator.Visited);
    }

    [Fact]
    public async Task SignInWithApple_SendsTheNameAppleGaveToTheApp()
    {
        // Apple ne donne le nom qu'à la première connexion, et jamais dans son jeton : c'est l'app qui le transmet.
        _externalSignIn.Credential = new ExternalCredential("apple-id-token", "Léa Martin");

        await _viewModel.SignInWithAppleCommand.ExecuteAsync(null);

        Assert.Equal(("apple", "apple-id-token", "Léa Martin"), Assert.Single(_authApi.SignIns));
        Assert.Equal(["home"], _navigator.Visited);
    }

    [Fact]
    public async Task ClosingTheProvidersWindow_StaysOnTheSignInScreen_WithoutAnError()
    {
        _externalSignIn.Credential = null;

        await _viewModel.SignInWithGoogleCommand.ExecuteAsync(null);

        Assert.Empty(_authApi.SignIns);
        Assert.Null(_store.Session);
        Assert.Empty(_navigator.Visited);
        Assert.Null(_viewModel.ErrorMessage);
    }

    [Fact]
    public async Task ProviderFailure_IsShownOnTheScreen()
    {
        _externalSignIn.Failure = new ExternalSignInException("Aucun compte Google sur ce téléphone.");

        await _viewModel.SignInWithGoogleCommand.ExecuteAsync(null);

        Assert.Equal("Aucun compte Google sur ce téléphone.", _viewModel.ErrorMessage);
        Assert.Empty(_navigator.Visited);
        Assert.False(_viewModel.IsBusy);
    }

    [Fact]
    public void ButtonsFollowWhatTheDeviceOffers()
    {
        // Sur Android : Google seulement, Apple n'existe que sur iPhone.
        _externalSignIn.Available.Remove(ExternalProvider.Apple);

        Assert.True(_viewModel.IsGoogleAvailable);
        Assert.False(_viewModel.IsAppleAvailable);
    }

    [Fact]
    public async Task SignInWithAName_StillWorksForDevelopment()
    {
        _viewModel.Name = "  Manon ";

        await _viewModel.SignInWithNameCommand.ExecuteAsync(null);

        Assert.Equal(("dev", string.Empty, "Manon"), Assert.Single(_authApi.SignIns));
        Assert.Equal(["home"], _navigator.Visited);
    }
}
