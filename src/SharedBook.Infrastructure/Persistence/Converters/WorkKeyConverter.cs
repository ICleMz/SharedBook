using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Persistence.Converters;

/// <summary>L'identifiant d'une œuvre est stocké tel quel (« OL93842W »), et revalidé à la lecture.</summary>
internal sealed class WorkKeyConverter() : ValueConverter<WorkKey, string>(key => key.Value, value => WorkKey.Parse(value));
