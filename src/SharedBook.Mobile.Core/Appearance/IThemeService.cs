namespace SharedBook.Mobile.Core.Appearance;

/// <summary>Le thème choisi par le lecteur. Par défaut, l'app suit le réglage du téléphone.</summary>
public enum ThemeChoice
{
    System,
    Light,
    Dark,
}

/// <summary>
/// Le thème de l'app, vu par les view models. L'implémentation (palette, réglage gardé sur le téléphone)
/// est dans le projet SharedBook.Mobile.
/// </summary>
public interface IThemeService
{
    ThemeChoice Choice { get; }

    /// <summary>Applique ce choix tout de suite, et le garde pour les prochains lancements.</summary>
    void Apply(ThemeChoice choice);
}
