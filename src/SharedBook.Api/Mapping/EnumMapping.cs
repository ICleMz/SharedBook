using ContractReadingMode = SharedBook.Contracts.Readings.ReadingMode;
using DomainReadingMode = SharedBook.Domain.Readings.ReadingMode;

namespace SharedBook.Api.Mapping;

/// <summary>
/// Passe d'une énumération des Contracts à son équivalent du Domain, et inversement.
/// Les deux côtés ont les mêmes noms de valeurs (un test d'architecture le vérifie) : on convertit par le nom.
/// </summary>
internal static class EnumMapping
{
    public static DomainReadingMode ToDomain(this ContractReadingMode mode) =>
        ConvertByName<ContractReadingMode, DomainReadingMode>(mode);

    public static ContractReadingMode ToContract(this DomainReadingMode mode) =>
        ConvertByName<DomainReadingMode, ContractReadingMode>(mode);

    public static TTo ConvertByName<TFrom, TTo>(TFrom value)
        where TFrom : struct, Enum
        where TTo : struct, Enum =>
        Enum.Parse<TTo>(value.ToString());
}
