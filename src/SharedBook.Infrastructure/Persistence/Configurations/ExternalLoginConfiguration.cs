using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> builder)
    {
        builder.ToTable("ExternalLogins");

        // Une clé composée : une identité Google donnée ne peut être reliée qu'à un seul compte.
        builder.HasKey(login => new { login.Provider, login.Subject });

        builder.Property(login => login.Provider);
        builder.Property(login => login.Subject).HasMaxLength(ExternalLogin.SubjectMaxLength).IsUnicode(false);
        builder.Property(login => login.UserId);
        builder.Property(login => login.LinkedAt);

        builder.HasIndex(login => login.UserId);
        builder.HasOne<User>().WithMany().HasForeignKey(login => login.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
