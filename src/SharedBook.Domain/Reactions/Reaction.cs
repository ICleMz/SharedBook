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

    /// <summary>Un vocal se signale dans les repères : c'est pour lui qu'on s'arrête au bon endroit.</summary>
    public bool IsVoice => Content is VoiceContent;

    /// <summary>
    /// Crée une réaction. On part de la lecture de l'auteur : c'est elle qui dit où il en est,
    /// et donc à quels chapitres il a le droit de réagir.
    /// </summary>
    /// <param name="id">
    /// L'identifiant, s'il est déjà choisi : l'app donne le sien à un vocal dès qu'il est enregistré, pour qu'un envoi
    /// rejoué après une coupure réseau soit reconnu au lieu de créer un doublon. Sans lui, un identifiant neuf est tiré.
    /// </param>
    public static Reaction Create(
        Reading authorReading,
        int chapter,
        ReactionContent content,
        ReactionVisibility visibility,
        DateTimeOffset now,
        ReactionId? id = null)
    {
        ArgumentNullException.ThrowIfNull(authorReading);
        ArgumentNullException.ThrowIfNull(content);
        EnsureDefined(visibility);

        if (id is { Value: var value } && value == Guid.Empty)
        {
            throw new DomainException("L'identifiant d'une réaction ne peut pas être vide.");
        }

        if (!authorReading.CanReactAt(chapter))
        {
            throw new DomainException(
                $"Impossible de réagir au chapitre {chapter} : seuls le chapitre en cours " +
                $"({authorReading.CurrentChapter}) et le dernier chapitre terminé sont possibles.");
        }

        return new Reaction(
            id ?? ReactionId.New(),
            authorReading.UserId,
            authorReading.BookId,
            chapter,
            content,
            visibility,
            now);
    }

    /// <summary>
    /// Un lecteur vient d'écouter ce vocal : sa pastille « nouveau » s'éteint, pour lui seul.
    /// C'est à l'appelant de vérifier d'abord que le lecteur a le droit de l'entendre (<see cref="IsVisibleTo"/>).
    /// </summary>
    public VoiceListen ListenedBy(UserId listenerId, DateTimeOffset now)
    {
        if (!IsVoice)
        {
            throw new DomainException("Seul un vocal s'écoute.");
        }

        if (listenerId == AuthorId)
        {
            throw new DomainException("L'auteur d'un vocal n'a pas de pastille « nouveau » à éteindre.");
        }

        return new VoiceListen(Id, listenerId, now);
    }

    /// <summary>Ce vocal attend-il encore d'être écouté par ce lecteur ? Jamais pour son auteur, ni pour un texte.</summary>
    public bool IsUnheardBy(UserId viewerId, bool hasListened) => IsVoice && viewerId != AuthorId && !hasListened;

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
    /// La règle centrale de SharedBook, écrite à ce seul endroit : ce qu'un lecteur peut voir de cette réaction.
    /// <list type="bullet">
    /// <item>L'auteur voit toujours ses propres réactions.</item>
    /// <item>Les autres ne voient rien sans accès : être ami de l'auteur, pour une réaction visible par ses amis,
    /// et avoir commencé le livre.</item>
    /// <item>Avec cet accès, le contenu se débloque en terminant le chapitre de la réaction.</item>
    /// <item>Avant, cela dépend du mode de lecture : rien (Surprise), un repère sans contenu (Repères),
    /// ou tout (Tout voir).</item>
    /// </list>
    /// </summary>
    /// <param name="viewerId">Le lecteur qui veut voir la réaction.</param>
    /// <param name="viewerReading">Sa lecture de ce livre, ou null s'il ne l'a pas commencé.</param>
    /// <param name="viewerIsFriendOfAuthor">Le lecteur et l'auteur de la réaction sont-ils amis ?</param>
    public ReactionDisclosure DisclosureTo(UserId viewerId, Reading? viewerReading, bool viewerIsFriendOfAuthor)
    {
        if (viewerId == AuthorId)
        {
            return ReactionDisclosure.Full;
        }

        if (viewerReading is not null && (viewerReading.UserId != viewerId || viewerReading.BookId != BookId))
        {
            throw new ArgumentException(
                "La lecture fournie doit être celle du lecteur, pour le livre de la réaction.",
                nameof(viewerReading));
        }

        var hasAccess = Visibility == ReactionVisibility.Friends && viewerIsFriendOfAuthor;
        if (!hasAccess || viewerReading is null)
        {
            return ReactionDisclosure.Hidden;
        }

        if (viewerReading.HasFinishedChapter(Chapter))
        {
            return ReactionDisclosure.Full;
        }

        return viewerReading.Mode switch
        {
            ReadingMode.Everything => ReactionDisclosure.Full,
            ReadingMode.Landmarks => ReactionDisclosure.Landmark,
            _ => ReactionDisclosure.Hidden,
        };
    }

    /// <summary>Le lecteur peut-il voir le contenu de cette réaction ? (voir <see cref="DisclosureTo"/>)</summary>
    public bool IsVisibleTo(UserId viewerId, Reading? viewerReading, bool viewerIsFriendOfAuthor) =>
        DisclosureTo(viewerId, viewerReading, viewerIsFriendOfAuthor) == ReactionDisclosure.Full;

    private static void EnsureDefined(ReactionVisibility visibility)
    {
        if (!Enum.IsDefined(visibility))
        {
            throw new ArgumentOutOfRangeException(nameof(visibility), visibility, "Visibilité inconnue.");
        }
    }
}
