using SharedBook.Domain.Books;
using SharedBook.Domain.Common;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Readings;

/// <summary>
/// La lecture d'un livre par un utilisateur : elle dit où il en est.
/// C'est sa position qui débloque les réactions des autres.
/// </summary>
public sealed class Reading
{
    private Reading(ReadingId id, UserId userId, BookId bookId, DateTimeOffset startedAt)
    {
        Id = id;
        UserId = userId;
        BookId = bookId;
        StartedAt = startedAt;
    }

    public ReadingId Id { get; }

    public UserId UserId { get; }

    public BookId BookId { get; }

    public DateTimeOffset StartedAt { get; }

    /// <summary>Le dernier chapitre terminé, ou 0 tant qu'aucun chapitre n'est terminé.</summary>
    public int LastFinishedChapter { get; private set; }

    /// <summary>Le chapitre en cours de lecture : celui qui suit le dernier chapitre terminé.</summary>
    public int CurrentChapter => LastFinishedChapter + 1;

    /// <summary>La date à laquelle le livre a été terminé, ou null si la lecture est en cours.</summary>
    public DateTimeOffset? FinishedAt { get; private set; }

    public bool IsFinished => FinishedAt is not null;

    /// <summary>Ce que le lecteur accepte de voir, à l'avance, des réactions placées plus loin que lui.</summary>
    public ReadingMode Mode { get; private set; }

    /// <summary>Sa note, une fois le livre terminé ; null tant qu'il ne l'a pas noté.</summary>
    public Rating? Rating { get; private set; }

    // La date est passée en paramètre plutôt que lue dans l'horloge :
    // les tests peuvent ainsi fixer le temps et rester reproductibles.
    public static Reading Start(UserId userId, BookId bookId, DateTimeOffset now, ReadingMode mode = ReadingMode.Landmarks)
    {
        EnsureDefined(mode);
        return new Reading(ReadingId.New(), userId, bookId, now) { Mode = mode };
    }

    /// <summary>
    /// Un livre lu avant d'utiliser SharedBook : la lecture est terminée dès son ajout, il peut le noter tout de suite,
    /// et toutes les réactions de ses amis lui sont ouvertes.
    /// </summary>
    public static Reading AlreadyRead(UserId userId, BookId bookId, DateTimeOffset now, ReadingMode mode = ReadingMode.Landmarks)
    {
        var reading = Start(userId, bookId, now, mode);
        reading.FinishBook(now);
        return reading;
    }

    /// <summary>Note le livre, ou change sa note. On ne note qu'un livre terminé : une note au chapitre 3 ne veut rien dire.</summary>
    public void Rate(Rating rating)
    {
        ArgumentNullException.ThrowIfNull(rating);

        if (!IsFinished)
        {
            throw new DomainException("On note un livre une fois qu'on l'a terminé.");
        }

        Rating = rating;
    }

    /// <summary>
    /// Change ce que le lecteur voit à l'avance. Possible à tout moment : revenir à un mode plus discret
    /// cache de nouveau ce qui n'est pas débloqué, même si le lecteur l'a déjà vu.
    /// </summary>
    public void ChangeMode(ReadingMode mode)
    {
        EnsureDefined(mode);
        Mode = mode;
    }

    /// <summary>
    /// Termine un chapitre. On peut avancer de plusieurs chapitres d'un coup (une longue session de lecture),
    /// mais jamais reculer : les réactions débloquées ont déjà été vues.
    /// </summary>
    public void FinishChapter(int chapter)
    {
        EnsureInProgress();

        if (chapter < 1)
        {
            throw new DomainException("Les chapitres sont numérotés à partir de 1.");
        }

        if (chapter <= LastFinishedChapter)
        {
            throw new DomainException(
                $"Le chapitre {chapter} est déjà terminé (dernier chapitre terminé : {LastFinishedChapter}).");
        }

        LastFinishedChapter = chapter;
    }

    /// <summary>Termine le livre : toutes ses réactions deviennent visibles.</summary>
    public void FinishBook(DateTimeOffset now)
    {
        EnsureInProgress();
        FinishedAt = now;
    }

    /// <summary>Indique si ce chapitre est terminé, ce qui débloque les réactions qui y sont placées.</summary>
    public bool HasFinishedChapter(int chapter) => IsFinished || chapter <= LastFinishedChapter;

    /// <summary>
    /// On peut réagir au chapitre en cours, ou au chapitre qu'on vient de terminer (pour réagir à sa fin).
    /// Pas plus loin en arrière : une réaction écrite au chapitre 20 mais placée au chapitre 5
    /// pourrait spoiler ceux qui n'en sont qu'au chapitre 6.
    /// </summary>
    public bool CanReactAt(int chapter) =>
        chapter == CurrentChapter || (chapter >= 1 && chapter == LastFinishedChapter);

    private void EnsureInProgress()
    {
        if (IsFinished)
        {
            throw new DomainException("Ce livre est déjà terminé.");
        }
    }

    private static void EnsureDefined(ReadingMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Mode de lecture inconnu.");
        }
    }
}
