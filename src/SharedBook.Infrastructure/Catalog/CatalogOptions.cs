namespace SharedBook.Infrastructure.Catalog;

/// <summary>Le réglage des catalogues de livres, lu dans la section « Catalog ».</summary>
public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    /// <summary>
    /// La clé d'API Google Books, créée dans la console Google Cloud. Sans elle, Google Books n'est pas interrogé :
    /// son quota anonyme, partagé entre tous les inconnus, est presque toujours épuisé. Open Library prend alors le relais.
    /// </summary>
    public string? GoogleBooksApiKey { get; set; }
}
