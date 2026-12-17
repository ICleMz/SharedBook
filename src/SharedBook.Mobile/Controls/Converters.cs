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

/// <summary>
/// Le style d'un élément qu'on peut choisir : <see cref="Normal"/>, ou <see cref="Selected"/> quand la valeur liée est vraie
/// (ou fausse, avec le paramètre « False »).
/// </summary>
/// <remarks>
/// Pourquoi pas un DataTrigger qui change la couleur ? Un trigger actif au moment où le thème change garde, en se
/// désactivant, la couleur d'avant : un bouton blanc sur fond sombre. Changer de style, lui, relit toutes les couleurs
/// dans la palette en place.
/// </remarks>
public sealed class SelectionStyleConverter : IValueConverter
{
    public Style? Normal { get; set; }

    public Style? Selected { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var selectedWhen = parameter is not string text || !bool.TryParse(text, out var expected) || expected;
        return value is bool flag && flag == selectedWhen ? Selected : Normal;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
