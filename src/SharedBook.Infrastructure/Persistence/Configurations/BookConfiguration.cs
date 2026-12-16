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

        builder.Property(book => book.Isbn);
        // Deux livres ne peuvent pas avoir le même ISBN (les livres sans ISBN ne sont pas concernés).
        builder.HasIndex(book => book.Isbn).IsUnique();

        builder.Property(book => book.Summary);
        builder.Property(book => book.CoverUrl).HasMaxLength(2048);
    }
}
