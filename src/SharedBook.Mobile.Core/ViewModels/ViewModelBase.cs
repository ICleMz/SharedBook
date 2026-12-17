using CommunityToolkit.Mvvm.ComponentModel;
using SharedBook.Mobile.Core.Api;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>
/// Ce que partagent tous les écrans : un indicateur de chargement et un message d'erreur lisible.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    /// <summary>
    /// Lance une action en affichant le chargement, et transforme ses erreurs en message pour l'écran.
    /// Une seule action à la fois : un double appui ne lance pas deux requêtes.
    /// </summary>
    protected async Task RunAsync(Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await action();
        }
        catch (ApiException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Impossible de joindre SharedBook. Vérifie ta connexion.";
        }
        catch (Session.ExternalSignInException exception)
        {
            ErrorMessage = exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
