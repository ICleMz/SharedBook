using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class ReadingConfiguration : IEntityTypeConfiguration<Reading>
{
    public void Configure(EntityTypeBuilder<Reading> builder)
    {
        builder.ToTable("Readings");

        builder.HasKey(reading => reading.Id);
        builder.Property(reading => reading.Id).ValueGeneratedNever();

        builder.Property(reading => reading.UserId);
        builder.Property(reading => reading.BookId);
        builder.Property(reading => reading.StartedAt);
        builder.Property(reading => reading.LastFinishedChapter);
        builder.Property(reading => reading.FinishedAt);
        builder.Property(reading => reading.Mode);

        // La note est un objet valeur facultatif, rangé dans une seule colonne « Rating » (de 1 à 5, null sans note).
        // Un type complexe plutôt qu'un convertisseur : la base peut ainsi calculer les moyennes elle-même.
        builder.ComplexProperty(reading => reading.Rating, rating =>
            rating.Property(value => value.Stars).HasColumnName("Rating"));

        // Une seule lecture par utilisateur et par livre (la relecture est une question ouverte).
        builder.HasIndex(reading => new { reading.UserId, reading.BookId }).IsUnique();

        // Clés étrangères sans propriété de navigation : le Domain ne référence que des identifiants.
        // Restrict : supprimer un utilisateur ou un livre qui a des lectures est refusé, pas fait en cascade.
        builder.HasOne<User>().WithMany().HasForeignKey(reading => reading.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Book>().WithMany().HasForeignKey(reading => reading.BookId).OnDelete(DeleteBehavior.Restrict);
    }
}
