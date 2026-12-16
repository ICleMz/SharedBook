using System.Text.Json;
using System.Text.Json.Serialization;

namespace SharedBook.Contracts;

/// <summary>
/// Écrit une énumération en texte, en minuscules (« friends » plutôt que 1 ou « Friends »).
/// Les nombres sont refusés : une valeur inconnue envoyée par erreur donne une erreur claire.
/// </summary>
/// <remarks>
/// Posé directement sur les énumérations : l'API et l'app produisent ainsi le même JSON, sans réglage de part et d'autre.
/// </remarks>
public sealed class CamelCaseEnumConverter<TEnum>() : JsonStringEnumConverter<TEnum>(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
    where TEnum : struct, Enum;
