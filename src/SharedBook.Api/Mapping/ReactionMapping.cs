using SharedBook.Application.Reactions;
using SharedBook.Contracts.Reactions;
using SharedBook.Domain.Reactions;
using ContractEmotion = SharedBook.Contracts.Reactions.Emotion;
using ContractReactionContent = SharedBook.Contracts.Reactions.ReactionContent;
using ContractVisibility = SharedBook.Contracts.Reactions.ReactionVisibility;
using DomainEmotion = SharedBook.Domain.Reactions.Emotion;
using DomainReactionContent = SharedBook.Domain.Reactions.ReactionContent;
using DomainVisibility = SharedBook.Domain.Reactions.ReactionVisibility;

namespace SharedBook.Api.Mapping;

/// <summary>
/// Traduit les objets d'échange (Contracts) en objets du Domain, et inversement.
/// </summary>
/// <remarks>
/// Les deux côtés ont des types de même nom (Emotion, ReactionVisibility…), mais restent séparés exprès :
/// l'app ne dépend pas du Domain, et le Domain peut évoluer sans casser l'app déjà installée sur les téléphones.
/// Les énumérations passent d'un côté à l'autre par leur nom (voir <see cref="EnumMapping"/>).
/// </remarks>
internal static class ReactionMapping
{
    public static DomainReactionContent ToDomain(this ContractReactionContent? content) => content switch
    {
        // Les constructeurs du Domain vérifient les règles (texte vide, trop long…) et lèvent une DomainException (400).
        EmotionReactionContent emotion => new EmotionContent(emotion.Emotion.ToDomain()),
        TextReactionContent text => new TextContent(text.Text),
        VoiceReactionContent => throw new BadHttpRequestException(
            "Un vocal se publie avec son fichier audio : PUT /books/{bookId}/chapters/{chapter}/voice-reactions/{reactionId}."),
        _ => throw new BadHttpRequestException("Le contenu de la réaction est manquant ou d'un type inconnu."),
    };

    public static ContractReactionContent ToContract(this DomainReactionContent content) => content switch
    {
        EmotionContent emotion => new EmotionReactionContent(emotion.Emotion.ToContract()),
        TextContent text => new TextReactionContent(text.Text),
        VoiceContent voice => new VoiceReactionContent((int)voice.Duration.TotalMilliseconds),
        _ => throw new NotSupportedException($"Le contenu {content.GetType().Name} n'est pas encore exposé par l'API."),
    };

    public static DomainVisibility ToDomain(this ContractVisibility visibility) =>
        EnumMapping.ConvertByName<ContractVisibility, DomainVisibility>(visibility);

    public static ContractVisibility ToContract(this DomainVisibility visibility) =>
        EnumMapping.ConvertByName<DomainVisibility, ContractVisibility>(visibility);

    public static ReactionResponse ToResponse(this ChapterReaction reaction) =>
        new(
            reaction.Id.Value,
            reaction.Chapter,
            reaction.AuthorId.Value,
            reaction.AuthorName,
            reaction.Content.ToContract(),
            reaction.Visibility.ToContract(),
            reaction.CreatedAt,
            reaction.IsUnheard);

    public static UpcomingReactionResponse ToResponse(this UpcomingReaction reaction) =>
        new(
            reaction.Id.Value,
            reaction.Chapter,
            reaction.AuthorName,
            reaction.IsVoice,
            reaction.Content?.ToContract(),
            reaction.CreatedAt,
            reaction.IsUnheard);

    private static DomainEmotion ToDomain(this ContractEmotion emotion) =>
        EnumMapping.ConvertByName<ContractEmotion, DomainEmotion>(emotion);

    private static ContractEmotion ToContract(this DomainEmotion emotion) =>
        EnumMapping.ConvertByName<DomainEmotion, ContractEmotion>(emotion);
}
