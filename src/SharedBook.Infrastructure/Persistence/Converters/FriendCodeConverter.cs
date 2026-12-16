using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Converters;

/// <summary>Le code ami est stocké sous sa forme affichée, « K7QM-4XPA ».</summary>
internal sealed class FriendCodeConverter()
    : ValueConverter<FriendCode, string>(code => code.Value, value => FriendCode.Parse(value));
