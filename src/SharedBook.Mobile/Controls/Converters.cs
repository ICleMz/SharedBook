using System.Globalization;

namespace SharedBook.Mobile.Controls;

/// <summary>Vrai si la valeur existe : sert à n'afficher un message d'erreur que s'il y en a un.</summary>
public sealed class IsNotNullConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not null && value is not string { Length: 0 };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>L'inverse d'un booléen : afficher un bouton seulement tant qu'un livre n'est pas terminé, par exemple.</summary>
public sealed class IsFalseConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is false;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is false;
}
