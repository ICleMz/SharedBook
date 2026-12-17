using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Books;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using SharedBook.Infrastructure.Persistence.Converters;

namespace SharedBook.Infrastructure.Persistence;

/// <summary>
/// La porte d'entrée vers la base de données. EF Core traduit les entités du Domain en tables,
/// grâce aux configurations du dossier Configurations.
/// </summary>
/// <remarks>
/// C'est aussi l'unité de travail des cas d'usage : EF Core suit déjà tous les objets chargés ou ajoutés,
/// et SaveChanges les enregistre en une seule transaction.
/// </remarks>
public sealed class SharedBookDbContext(DbContextOptions<SharedBookDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Book> Books => Set<Book>();

    public DbSet<Reading> Readings => Set<Reading>();

    public DbSet<Reaction> Reactions => Set<Reaction>();

    public DbSet<VoiceListen> VoiceListens => Set<VoiceListen>();

    public DbSet<Friendship> Friendships => Set<Friendship>();

    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();

    public DbSet<Session> Sessions => Set<Session>();

    // Implémentation explicite : SaveChangesAsync de EF Core renvoie le nombre de lignes modifiées,
    // un détail qui n'intéresse pas l'Application.
    Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) => SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SharedBookDbContext).Assembly);

    // Les conventions s'appliquent à toutes les propriétés d'un type donné, dans toutes les entités :
    // on décrit une fois comment stocker un UserId, plutôt que dans chaque table qui en contient un.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<UserId>().HaveConversion<UserIdConverter>();
        configurationBuilder.Properties<BookId>().HaveConversion<BookIdConverter>();
        configurationBuilder.Properties<ReadingId>().HaveConversion<ReadingIdConverter>();
        configurationBuilder.Properties<ReactionId>().HaveConversion<ReactionIdConverter>();
        configurationBuilder.Properties<FriendshipId>().HaveConversion<FriendshipIdConverter>();
        configurationBuilder.Properties<SessionId>().HaveConversion<SessionIdConverter>();

        configurationBuilder.Properties<Isbn>().HaveConversion<IsbnConverter>().HaveMaxLength(13).AreUnicode(false);
        configurationBuilder.Properties<WorkKey>().HaveConversion<WorkKeyConverter>().HaveMaxLength(WorkKey.MaxLength).AreUnicode(false);
        configurationBuilder.Properties<FriendCode>().HaveConversion<FriendCodeConverter>()
            .HaveMaxLength(FriendCode.Length).AreFixedLength().AreUnicode(false);

        // Les énumérations sont stockées en texte ("Friends" plutôt que 1) : la base reste lisible,
        // et réordonner les valeurs dans le code ne corrompt pas les données.
        configurationBuilder.Properties<ReactionVisibility>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FriendshipStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<LoginProvider>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ReadingMode>().HaveConversion<string>().HaveMaxLength(20);
    }
}
