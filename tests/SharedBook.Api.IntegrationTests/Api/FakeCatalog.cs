using System.Collections.Concurrent;
using System.Security.Cryptography;
using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Domain.Books;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// Remplace Google Books et Open Library pendant les tests de l'API : on ne dépend ni du réseau ni de leurs quotas.
/// Les vrais adaptateurs sont testés à part (dossier Catalog).
/// </summary>
public sealed class FakeCatalog : IBookCatalog
{
    /// <summary>Une recherche contenant ce mot simule une panne de tous les catalogues.</summary>
    public const string OutageKeyword = "panne";

    private readonly ConcurrentDictionary<Isbn, CatalogBook> _books = new();

    /// <summary>Ajoute au catalogue un livre inédit, avec un ISBN que personne d'autre n'utilise.</summary>
    public CatalogBook Publish(string title, string author)
    {
        var book = new CatalogBook(NewIsbn(), title, [author], Summary: $"Résumé de « {title} ».", CoverUrl: null);
        _books[book.Isbn] = book;
        return book;
    }

    /// <summary>Ajoute au catalogue une édition de cette œuvre, avec un ISBN que personne d'autre n'utilise.</summary>
    public CatalogBook PublishEditionOf(WorkKey workKey, string title, string author)
    {
        var book = new CatalogBook(NewIsbn(), title, [author], Summary: $"Résumé de « {title} ».", CoverUrl: null, workKey);
        _books[book.Isbn] = book;
        return book;
    }

    /// <summary>Une œuvre inédite : les tests partagent la même base, où une œuvre n'existe qu'une fois.</summary>
    public static WorkKey NewWorkKey() => WorkKey.Parse($"OL{RandomNumberGenerator.GetInt32(100_000_000, 999_999_999)}W");

    public Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        if (text.Contains(OutageKeyword, StringComparison.OrdinalIgnoreCase))
        {
            throw new CatalogUnavailableException("Aucun catalogue de livres ne répond pour l'instant.");
        }

        return Task.FromResult<IReadOnlyList<CatalogBook>>(
            [.. _books.Values.Where(book => book.Title.Contains(text, StringComparison.OrdinalIgnoreCase))]);
    }

    public Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken) =>
        Task.FromResult(_books.GetValueOrDefault(isbn));

    /// <summary>
    /// Un ISBN-13 valide tiré au hasard : les tests partagent la même base, où deux livres ne peuvent pas avoir le même ISBN.
    /// </summary>
    public static Isbn NewIsbn()
    {
        var digits = "979" + string.Concat(Enumerable.Range(0, 9).Select(_ => RandomNumberGenerator.GetInt32(10)));
        var sum = digits.Select((digit, index) => (digit - '0') * (index % 2 == 0 ? 1 : 3)).Sum();
        return Isbn.Parse(digits + ((10 - (sum % 10)) % 10));
    }
}
