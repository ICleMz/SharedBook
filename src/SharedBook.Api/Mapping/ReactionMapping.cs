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
/// </remarks>
internal static class ReactionMapping
{
    public static DomainReactionContent ToDomain(this ContractReactionContent? content) => content switch
    {
        // Les constructeurs du Domain vérifient les règles (texte vide, trop long…) et lèvent une DomainException (400).
        EmotionReactionContent emotion => new EmotionContent(emotion.Emotion.ToDomain()),
        TextReactionContent text => new TextContent(text.Text),
        _ => throw new BadHttpRequestException("Le contenu de la réaction est manquant ou d'un type inconnu."),
    };

    public static ContractReactionContent ToContract(this DomainReactionContent content) => content switch
    {
        EmotionContent emotion => new EmotionReactionContent(emotion.Emotion.ToContract()),
        TextContent text => new TextReactionContent(text.Text),
        _ => throw new NotSupportedException($"Le contenu {content.GetType().Name} n'est pas encore exposé par l'API."),
    };

    public static DomainVisibility ToDomain(this ContractVisibility visibility) =>
        ConvertByName<ContractVisibility, DomainVisibility>(visibility);

    public static ContractVisibility ToContract(this DomainVisibility visibility) =>
        ConvertByName<DomainVisibility, ContractVisibility>(visibility);

    public static ReactionResponse ToResponse(this ChapterReaction reaction) =>
        new(
            reaction.Id.Value,
            reaction.AuthorId.Value,
            reaction.AuthorName,
            reaction.Content.ToContract(),
            reaction.Visibility.ToContract(),
            reaction.CreatedAt);

    private static DomainEmotion ToDomain(this ContractEmotion emotion) =>
        ConvertByName<ContractEmotion, DomainEmotion>(emotion);

    private static ContractEmotion ToContract(this DomainEmotion emotion) =>
        ConvertByName<DomainEmotion, ContractEmotion>(emotion);

    // Les énumérations ont les mêmes noms des deux côtés (un test le vérifie) : on passe d'une valeur à l'autre par son nom.
    private static TTo ConvertByName<TFrom, TTo>(TFrom value)
        where TFrom : struct, Enum
        where TTo : struct, Enum =>
        Enum.Parse<TTo>(value.ToString());
}
