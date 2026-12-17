using CommunityToolkit.Mvvm.ComponentModel;
using SharedBook.Mobile.Core.Appearance;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Un thème proposé au choix dans le profil.</summary>
public sealed partial class ThemeOption(ThemeChoice choice) : ObservableObject
{
    public ThemeChoice Choice { get; } = choice;

    public string Label { get; } = choice switch
    {
        ThemeChoice.Light => "Clair",
        ThemeChoice.Dark => "Sombre",
        _ => "Automatique",
    };

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public static IReadOnlyList<ThemeOption> CreateAll() =>
        [new(ThemeChoice.System), new(ThemeChoice.Light), new(ThemeChoice.Dark)];

    public static string DescriptionFor(ThemeChoice choice) => choice switch
    {
        ThemeChoice.Light => "L'app reste claire, même quand le téléphone passe en sombre.",
        ThemeChoice.Dark => "L'app reste sombre, idéale pour lire le soir.",
        _ => "L'app suit le réglage du téléphone : claire le jour, sombre le soir si tu l'as choisi.",
    };
}
