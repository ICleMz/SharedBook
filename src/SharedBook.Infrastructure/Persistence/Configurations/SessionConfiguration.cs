using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Application.Accounts;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Sessions");

        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).ValueGeneratedNever();

        builder.Property(session => session.UserId);
        // Une empreinte SHA-256 en hexadécimal : toujours 64 caractères, donc char(64).
        builder.Property(session => session.RefreshTokenHash)
            .HasMaxLength(RefreshTokens.HashLength).IsFixedLength().IsUnicode(false);
        builder.Property(session => session.PreviousRefreshTokenHash)
            .HasMaxLength(RefreshTokens.HashLength).IsFixedLength().IsUnicode(false);
        builder.Property(session => session.CreatedAt);
        builder.Property(session => session.ExpiresAt);
        builder.Property(session => session.RevokedAt);

        // On retrouve une session par l'empreinte de son jeton : en cours ou précédent.
        builder.HasIndex(session => session.RefreshTokenHash).IsUnique();
        builder.HasIndex(session => session.PreviousRefreshTokenHash);
        builder.HasIndex(session => session.UserId);

        builder.HasOne<User>().WithMany().HasForeignKey(session => session.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
