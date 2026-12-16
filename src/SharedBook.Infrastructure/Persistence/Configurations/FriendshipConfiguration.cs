using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        // Filet de sécurité en base, en plus de la règle du Domain : on ne peut pas être ami avec soi-même.
        builder.ToTable("Friendships", table =>
            table.HasCheckConstraint("CK_Friendships_NotSelf", "[RequesterId] <> [AddresseeId]"));

        builder.HasKey(friendship => friendship.Id);
        builder.Property(friendship => friendship.Id).ValueGeneratedNever();

        builder.Property(friendship => friendship.RequesterId);
        builder.Property(friendship => friendship.AddresseeId);
        builder.Property(friendship => friendship.Status);
        builder.Property(friendship => friendship.RequestedAt);
        builder.Property(friendship => friendship.AcceptedAt);

        // Une seule demande de A vers B. La demande inverse (de B vers A) sera vérifiée par la couche Application.
        builder.HasIndex(friendship => new { friendship.RequesterId, friendship.AddresseeId }).IsUnique();
        builder.HasIndex(friendship => friendship.AddresseeId);

        builder.HasOne<User>().WithMany().HasForeignKey(friendship => friendship.RequesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(friendship => friendship.AddresseeId).OnDelete(DeleteBehavior.Restrict);
    }
}
