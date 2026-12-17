using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Configurations;

// Une classe de configuration par entité : la façon de stocker un utilisateur est décrite ici,
// et le Domain n'a pas à savoir qu'une base de données existe.
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.Id);
        // L'identifiant est créé par le Domain, pas par la base.
        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.Property(user => user.DisplayName).HasMaxLength(User.DisplayNameMaxLength);
        builder.Property(user => user.DefaultVisibility);
        builder.Property(user => user.DefaultReadingMode);

        // On retrouve un lecteur par son code ami, qui ne doit appartenir qu'à lui.
        builder.Property(user => user.FriendCode);
        builder.HasIndex(user => user.FriendCode).IsUnique();
    }
}
