using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedBook.Domain.Reactions;

namespace SharedBook.Infrastructure.Persistence.Converters;

/// <summary>
/// Le contenu d'une réaction (émotion, texte ou vocal) est stocké dans une seule colonne, au format JSON :
/// <c>{"type":"emotion","emotion":"Shock"}</c>, <c>{"type":"text","text":"…"}</c>, <c>{"type":"voice","durationMs":42000}</c>.
/// </summary>
/// <remarks>
/// EF Core ne sait pas répartir une hiérarchie d'objets valeur sur plusieurs colonnes.
/// Le JSON garde le Domain intact, au prix de requêtes SQL un peu moins directes sur le contenu
/// (SQL Server sait tout de même lire du JSON, par exemple pour compter les émotions).
/// </remarks>
internal sealed class ReactionContentConverter() : ValueConverter<ReactionContent, string>(
    content => ReactionContentJson.Serialize(content),
    json => ReactionContentJson.Deserialize(json));

internal static class ReactionContentJson
{
    private const string EmotionType = "emotion";
    private const string TextType = "text";
    private const string VoiceType = "voice";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(ReactionContent content)
    {
        var stored = content switch
        {
            EmotionContent emotion => new StoredContent(EmotionType, Emotion: emotion.Emotion),
            TextContent text => new StoredContent(TextType, Text: text.Text),
            VoiceContent voice => new StoredContent(VoiceType, DurationMs: (long)voice.Duration.TotalMilliseconds),
            _ => throw new NotSupportedException($"Type de contenu non géré : {content.GetType().Name}."),
        };

        return JsonSerializer.Serialize(stored, Options);
    }

    public static ReactionContent Deserialize(string json)
    {
        var stored = JsonSerializer.Deserialize<StoredContent>(json, Options)
            ?? throw new InvalidOperationException("Contenu de réaction vide en base.");

        return stored.Type switch
        {
            EmotionType => new EmotionContent(stored.Emotion ?? throw Corrupted(json)),
            TextType => new TextContent(stored.Text ?? throw Corrupted(json)),
            VoiceType => new VoiceContent(TimeSpan.FromMilliseconds(stored.DurationMs ?? throw Corrupted(json))),
            _ => throw Corrupted(json),
        };
    }

    private static InvalidOperationException Corrupted(string json) =>
        new($"Contenu de réaction illisible en base : {json}");

    private sealed record StoredContent(
        string Type,
        Emotion? Emotion = null,
        string? Text = null,
        long? DurationMs = null);
}
