using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");

        builder.HasKey(book => book.Id);
        builder.Property(book => book.Id).ValueGeneratedNever();

        builder.Property(book => book.Title).HasMaxLength(Book.TitleMaxLength);

        // Une liste de textes : EF Core la stocke en JSON dans une seule colonne (["Auteur 1","Auteur 2"]).
        builder.PrimitiveCollection(book => book.Authors);

        // Une œuvre n'existe qu'une fois : ses éditions la rejoignent au lieu de créer un autre livre.
        // Les livres dont l'œuvre est inconnue ne sont pas concernés (l'index ignore les valeurs nulles).
        builder.Property(book => book.WorkKey);
        builder.HasIndex(book => book.WorkKey).IsUnique();

        builder.Property(book => book.Summary);
        builder.Property(book => book.CoverUrl).HasMaxLength(2048);

        // Les éditions appartiennent au livre : une table à part, une ligne par ISBN.
        // L'ISBN en est la clé : une édition ne peut appartenir qu'à un seul livre.
        builder.OwnsMany(book => book.Editions, editions =>
        {
            editions.ToTable("BookEditions");
            editions.WithOwner().HasForeignKey("BookId");
            editions.Property(edition => edition.Isbn);
            editions.HasKey(edition => edition.Isbn);
        });
        builder.Navigation(book => book.Editions).HasField("_editions");
    }
}
