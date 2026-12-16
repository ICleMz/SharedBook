using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Persistence.Converters;

/// <summary>Un ISBN est stocké comme un texte de 13 chiffres, et revalidé à la lecture.</summary>
internal sealed class IsbnConverter() : ValueConverter<Isbn, string>(isbn => isbn.Value, value => Isbn.Parse(value));
