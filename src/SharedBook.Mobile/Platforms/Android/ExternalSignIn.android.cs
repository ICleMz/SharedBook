using Android.OS;
using Android.Runtime;
using AndroidX.Credentials;
using AndroidX.Credentials.Exceptions;
using SharedBook.Mobile.Core.Session;
using Xamarin.GoogleAndroid.Libraries.Identity.GoogleId;

namespace SharedBook.Mobile.Services;

/// <summary>
/// Sur Android, la connexion Google passe par le gestionnaire d'identifiants du téléphone (Credential Manager) :
/// il affiche les comptes Google du téléphone, et remet directement un jeton d'identité émis pour le client
/// « Application Web » de SharedBook. « Se connecter avec Apple » n'est pas proposé sur Android.
/// </summary>
public sealed partial class ExternalSignIn
{
    /// <summary>Le type des identifiants que renvoie la bibliothèque de Google.</summary>
    private const string GoogleIdTokenCredentialType = "com.google.android.libraries.identity.googleid.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL";

    private partial bool IsGoogleSupported => SignInSettings.GoogleWebClientId.Length > 0;

    private partial bool IsAppleSupported => false;

    private partial async Task<ExternalCredential?> SignInWithGoogleAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await AskGoogleAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not ExternalSignInException)
        {
            // Une erreur que l'on n'attendait pas : un message plutôt qu'une app qui se ferme.
            throw new ExternalSignInException("La connexion avec Google a échoué. Réessaie dans un instant.", exception);
        }
    }

    private static async Task<ExternalCredential?> AskGoogleAsync(CancellationToken cancellationToken)
    {
        var activity = Platform.CurrentActivity
            ?? throw new ExternalSignInException("L'app n'est pas au premier plan : réessaie.");

        // « Se connecter avec Google » : la fenêtre complète, qui permet aussi d'ajouter un compte.
        var option = new GetSignInWithGoogleOption.Builder(SignInSettings.GoogleWebClientId).Build();
        var request = new GetCredentialRequest([option]);

        var callback = new CredentialCallback();
        using var signal = new CancellationSignal();
        using var registration = cancellationToken.Register(signal.Cancel);

        // La réponse arrive sur le fil principal : le rappel ne fait que terminer la tâche, c'est immédiat.
        var executor = AndroidX.Core.Content.ContextCompat.GetMainExecutor(activity)
            ?? throw new ExternalSignInException("L'app n'est pas prête : réessaie.");
        ICredentialManager.Create(activity).GetCredentialAsync(activity, request, signal, executor, callback);
        var response = await callback.Result;
        if (response is null)
        {
            return null; // la personne a fermé la fenêtre
        }

        if (response.Credential is not CustomCredential { Type: GoogleIdTokenCredentialType } credential)
        {
            throw new ExternalSignInException("Google n'a pas renvoyé de compte utilisable.");
        }

        var google = GoogleIdTokenCredential.CreateFrom(credential.Data);
        return new ExternalCredential(google.IdToken, google.DisplayName);
    }

    private partial Task<ExternalCredential?> SignInWithAppleAsync(CancellationToken cancellationToken) =>
        throw new ExternalSignInException("« Se connecter avec Apple » n'est proposé que sur iPhone.");

    /// <summary>Transforme le rappel Java du gestionnaire d'identifiants en tâche .NET qu'on peut attendre.</summary>
    private sealed class CredentialCallback : Java.Lang.Object, ICredentialManagerCallback
    {
        private readonly TaskCompletionSource<GetCredentialResponse?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<GetCredentialResponse?> Result => _result.Task;

        public void OnResult(Java.Lang.Object? result) => _result.TrySetResult(result?.JavaCast<GetCredentialResponse>());

        public void OnError(Java.Lang.Object? error)
        {
            // Le rappel est générique côté Java : l'erreur arrive comme un simple objet, qu'on reconvertit.
            var exception = error?.JavaCast<GetCredentialException>();
            var javaClass = error?.Class.SimpleName;

            if (exception is GetCredentialCancellationException || javaClass == nameof(GetCredentialCancellationException))
            {
                _result.TrySetResult(null);
            }
            else if (exception is NoCredentialException || javaClass == nameof(NoCredentialException))
            {
                _result.TrySetException(new ExternalSignInException(
                    "Aucun compte Google sur ce téléphone. Ajoute-en un dans les réglages, puis réessaie."));
            }
            else
            {
                _result.TrySetException(new ExternalSignInException(
                    "La connexion avec Google a échoué. Réessaie dans un instant.", exception));
            }
        }
    }
}
