namespace SharedBook.Mobile.Core.Navigation;

/// <summary>
/// La navigation entre les écrans, vue par les view models. Ils ne connaissent pas MAUI :
/// l'implémentation (avec Shell) est dans le projet SharedBook.Mobile.
/// </summary>
public interface INavigator
{
    Task GoToAsync(string route, IDictionary<string, object>? parameters = null);

    /// <summary>Remplace l'écran actuel par un autre : le retour arrière ne le fera pas réapparaître.</summary>
    Task ReplaceWithAsync(string route, IDictionary<string, object>? parameters = null);

    Task GoBackAsync();

    Task ShowHomeAsync();

    Task ShowSignInAsync();
}

/// <summary>Un view model qui reçoit des paramètres de navigation (l'identifiant du livre à afficher, par exemple).</summary>
public interface IReceivesParameters
{
    void Receive(IDictionary<string, object> parameters);
}

/// <summary>Les noms des écrans, partagés entre les view models et le Shell de l'app.</summary>
public static class Routes
{
    public const string SignIn = "signin";
    public const string Readings = "readings";
    public const string Friends = "friends";
    public const string Profile = "profile";
    public const string Book = "book";
    public const string Revelation = "revelation";
    public const string React = "react";
    public const string AddBook = "addbook";

    public const string BookIdParameter = "bookId";
    public const string ChapterParameter = "chapter";

    /// <summary>Le premier chapitre d'une session de lecture : la révélation montre tout, de lui jusqu'au chapitre terminé.</summary>
    public const string FromChapterParameter = "fromChapter";
}

/// <summary>Le partage d'un texte (le code ami, par exemple) par les applications du téléphone.</summary>
public interface IShareService
{
    Task ShareTextAsync(string title, string text);
}

/// <summary>Les boîtes de dialogue du téléphone.</summary>
public interface IDialogService
{
    /// <summary>Demande une confirmation ; vrai si l'utilisateur accepte.</summary>
    Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);

    /// <summary>Un simple message, avec un bouton pour le fermer.</summary>
    Task AlertAsync(string title, string message, string close);
}
