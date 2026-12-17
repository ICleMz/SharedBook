using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Configurations;

internal sealed class VoiceListenConfiguration : IEntityTypeConfiguration<VoiceListen>
{
    public void Configure(EntityTypeBuilder<VoiceListen> builder)
    {
        builder.ToTable("VoiceListens");

        // Une écoute par lecteur et par vocal. Le lecteur en tête : la question posée est toujours
        // « parmi ces vocaux, lesquels ai-je écoutés ? ».
        builder.HasKey(listen => new { listen.ListenerId, listen.ReactionId });

        builder.Property(listen => listen.ListenedAt);

        builder.HasOne<Reaction>().WithMany().HasForeignKey(listen => listen.ReactionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(listen => listen.ListenerId).OnDelete(DeleteBehavior.Restrict);
    }
}
