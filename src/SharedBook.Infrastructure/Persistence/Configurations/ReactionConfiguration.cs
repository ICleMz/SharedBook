using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using SharedBook.Infrastructure.Persistence.Converters;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class ReactionConfiguration : IEntityTypeConfiguration<Reaction>
{
    public void Configure(EntityTypeBuilder<Reaction> builder)
    {
        builder.ToTable("Reactions");

        builder.HasKey(reaction => reaction.Id);
        builder.Property(reaction => reaction.Id).ValueGeneratedNever();

        builder.Property(reaction => reaction.AuthorId);
        builder.Property(reaction => reaction.BookId);
        builder.Property(reaction => reaction.Chapter);
        builder.Property(reaction => reaction.Visibility);
        builder.Property(reaction => reaction.CreatedAt);

        builder.Property(reaction => reaction.Content)
            .HasConversion<ReactionContentConverter>()
            .HasMaxLength(2000);

        // La requête la plus fréquente : « les réactions de ce livre jusqu'au chapitre N ».
        builder.HasIndex(reaction => new { reaction.BookId, reaction.Chapter });

        builder.HasOne<User>().WithMany().HasForeignKey(reaction => reaction.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Book>().WithMany().HasForeignKey(reaction => reaction.BookId).OnDelete(DeleteBehavior.Restrict);
    }
}
