using SharedBook.Domain.Books;
using SharedBook.Domain.Common;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Reactions;

/// <summary>Une réaction laissée par un lecteur à un chapitre précis d'un livre.</summary>
public sealed class Reaction
{
    private Reaction(
        ReactionId id,
        UserId authorId,
        BookId bookId,
        int chapter,
        ReactionContent content,
        ReactionVisibility visibility,
        DateTimeOffset createdAt)
    {
        Id = id;
        AuthorId = authorId;
        BookId = bookId;
        Chapter = chapter;
        Content = content;
        Visibility = visibility;
        CreatedAt = createdAt;
    }

    public ReactionId Id { get; }

    public UserId AuthorId { get; }

    public BookId BookId { get; }

    /// <summary>Le chapitre où la réaction est placée.</summary>
    public int Chapter { get; }

    public ReactionContent Content { get; }

    public ReactionVisibility Visibility { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Crée une réaction. On part de la lecture de l'auteur : c'est elle qui dit où il en est,
    /// et donc à quels chapitres il a le droit de réagir.
    /// </summary>
    public static Reaction Create(
        Reading authorReading,
        int chapter,
        ReactionContent content,
        ReactionVisibility visibility,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(authorReading);
        ArgumentNullException.ThrowIfNull(content);
        EnsureDefined(visibility);

        if (!authorReading.CanReactAt(chapter))
        {
            throw new DomainException(
                $"Impossible de réagir au chapitre {chapter} : seuls le chapitre en cours " +
                $"({authorReading.CurrentChapter}) et le dernier chapitre terminé sont possibles.");
        }

        return new Reaction(
            ReactionId.New(),
            authorReading.UserId,
            authorReading.BookId,
            chapter,
            content,
            visibility,
            now);
    }

    public void ChangeVisibility(UserId requestedBy, ReactionVisibility visibility)
    {
        EnsureDefined(visibility);

        if (requestedBy != AuthorId)
        {
            throw new DomainException("Seul l'auteur d'une réaction peut changer sa visibilité.");
        }

        Visibility = visibility;
    }

    /// <summary>
    /// La règle centrale de SharedBook : un lecteur voit une réaction si son auteur lui y a donné accès
    /// ET s'il a terminé le chapitre où elle est placée. L'auteur, lui, voit toujours ses propres réactions.
    /// </summary>
    /// <param name="viewerId">Le lecteur qui veut voir la réaction.</param>
    /// <param name="viewerReading">Sa lecture de ce livre, ou null s'il ne l'a pas commencé.</param>
    /// <param name="viewerIsFriendOfAuthor">Le lecteur et l'auteur de la réaction sont-ils amis ?</param>
    public bool IsVisibleTo(UserId viewerId, Reading? viewerReading, bool viewerIsFriendOfAuthor)
    {
        if (viewerId == AuthorId)
        {
            return true;
        }

        if (viewerReading is not null && (viewerReading.UserId != viewerId || viewerReading.BookId != BookId))
        {
            throw new ArgumentException(
                "La lecture fournie doit être celle du lecteur, pour le livre de la réaction.",
                nameof(viewerReading));
        }

        var hasAccess = Visibility == ReactionVisibility.Friends && viewerIsFriendOfAuthor;
        var hasFinishedChapter = viewerReading?.HasFinishedChapter(Chapter) ?? false;

        return hasAccess && hasFinishedChapter;
    }

    private static void EnsureDefined(ReactionVisibility visibility)
    {
        if (!Enum.IsDefined(visibility))
        {
            throw new ArgumentOutOfRangeException(nameof(visibility), visibility, "Visibilité inconnue.");
        }
    }
}
