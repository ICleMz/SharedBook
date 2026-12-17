using System.Collections.ObjectModel;
using System.Net;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Books;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Un résultat de recherche. S'il est déjà dans SharedBook, on le commence directement.</summary>
public sealed record CatalogResult(Guid? BookId, string Isbn, string Title, string Authors, string CoverColor)
{
    public bool IsInSharedBook => BookId is not null;

    public string ActionText => IsInSharedBook ? "Commencer" : "Ajouter et commencer";

    public static CatalogResult From(CatalogBookResponse book) =>
        new(book.BookId, book.Isbn, book.Title, string.Join(", ", book.Authors), Covers.ColorFor(book.Title));
}

/// <summary>Chercher un livre dans les catalogues publics, l'ajouter à SharedBook et le commencer.</summary>
public sealed partial class AddBookViewModel(IApiClient api, INavigator navigator) : ViewModelBase
{
    public ObservableCollection<CatalogResult> Results { get; } = [];

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ResultsTitle { get; set; }

    [RelayCommand]
    private Task SearchAsync() => RunAsync(async () =>
    {
        var books = await api.SearchBooksAsync(SearchText, CancellationToken.None);

        Results.Clear();
        foreach (var book in books)
        {
            Results.Add(CatalogResult.From(book));
        }

        ResultsTitle = books.Count switch
        {
            0 => "Aucun livre trouvé",
            1 => "1 résultat",
            _ => $"{books.Count} résultats",
        };
    });

    [RelayCommand]
    private Task ChooseAsync(CatalogResult result) => RunAsync(async () =>
    {
        var bookId = result.BookId ?? (await api.AddBookAsync(result.Isbn, CancellationToken.None)).Id;
        try
        {
            await api.StartReadingAsync(bookId, CancellationToken.None);
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Conflict)
        {
            // Déjà commencé : on ouvre simplement le livre.
        }

        await navigator.ReplaceWithAsync(Routes.Book, new Dictionary<string, object> { [Routes.BookIdParameter] = bookId });
    });
}
