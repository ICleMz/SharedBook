using SharedBook.Domain.Common;

namespace SharedBook.Domain.Reactions;

/// <summary>Le contenu d'une réaction : une émotion, un texte ou un vocal.</summary>
public abstract record ReactionContent
{
    // Constructeur privé au Domain : aucun autre type de contenu ne peut être inventé ailleurs.
    private protected ReactionContent()
    {
    }
}

/// <summary>Une réaction rapide, en un geste.</summary>
public sealed record EmotionContent : ReactionContent
{
    public EmotionContent(Emotion emotion)
    {
        if (!Enum.IsDefined(emotion))
        {
            throw new ArgumentOutOfRangeException(nameof(emotion), emotion, "Émotion inconnue.");
        }

        Emotion = emotion;
    }

    public Emotion Emotion { get; }
}

/// <summary>Une réaction écrite.</summary>
public sealed record TextContent : ReactionContent
{
    public const int MaxLength = 1000;

    public TextContent(string text)
    {
        var trimmed = text?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Une réaction écrite ne peut pas être vide.");
        }

        if (trimmed.Length > MaxLength)
        {
            throw new DomainException($"Une réaction écrite ne peut pas dépasser {MaxLength} caractères.");
        }

        Text = trimmed;
    }

    public string Text { get; }
}

/// <summary>
/// Un vocal. Le fichier audio lui-même n'est pas ici : il vit dans le stockage de fichiers,
/// et l'Infrastructure le retrouve à partir de l'identifiant de la réaction.
/// </summary>
public sealed record VoiceContent : ReactionContent
{
    public static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(3);

    public VoiceContent(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new DomainException("Un vocal doit durer plus de 0 seconde.");
        }

        if (duration > MaxDuration)
        {
            throw new DomainException($"Un vocal ne peut pas dépasser {MaxDuration.TotalMinutes} minutes.");
        }

        Duration = duration;
    }

    public TimeSpan Duration { get; }
}
