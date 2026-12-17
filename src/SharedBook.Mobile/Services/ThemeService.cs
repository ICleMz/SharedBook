using SharedBook.Mobile.Core.Appearance;
using SharedBook.Mobile.Resources.Styles;

namespace SharedBook.Mobile.Services;

/// <summary>
/// Applique le thème : la palette des écrans (LightColors ou DarkColors), et le thème du système pour ce que l'app
/// ne dessine pas elle-même (boîtes de dialogue, clavier). Le choix est gardé dans les préférences du téléphone.
/// </summary>
/// <remarks>
/// Les écrans lisent leurs couleurs en DynamicResource : remplacer la palette suffit à les redessiner, sans redémarrer.
/// </remarks>
public sealed class ThemeService : IThemeService
{
    private const string PreferenceKey = "sharedbook.theme";

    private Application? _application;

    public ThemeChoice Choice { get; private set; } = ThemeChoice.System;

    /// <summary>À appeler une fois, au démarrage : relit le choix enregistré et suit les changements du téléphone.</summary>
    public void Initialize(Application application)
    {
        _application = application;
        Choice = Enum.TryParse<ThemeChoice>(Preferences.Default.Get(PreferenceKey, nameof(ThemeChoice.System)), out var saved)
            ? saved
            : ThemeChoice.System;

        // Le téléphone passe en sombre (ou l'app change de thème) : on change de palette.
        application.RequestedThemeChanged += (_, _) => ApplyPalette();
        ApplyChoice();
    }

    public void Apply(ThemeChoice choice)
    {
        Choice = choice;
        Preferences.Default.Set(PreferenceKey, choice.ToString());
        ApplyChoice();
    }

    private void ApplyChoice()
    {
        if (_application is null)
        {
            return;
        }

        _application.UserAppTheme = Choice switch
        {
            ThemeChoice.Light => AppTheme.Light,
            ThemeChoice.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified,
        };

        ApplyPalette();
    }

    /// <summary>
    /// Met en place la palette du thème effectif : celui choisi dans l'app, sinon celui du téléphone
    /// (c'est ce que renvoie RequestedTheme).
    /// </summary>
    private void ApplyPalette()
    {
        if (_application is null)
        {
            return;
        }

        var wantsDark = _application.RequestedTheme == AppTheme.Dark;
        var dictionaries = _application.Resources.MergedDictionaries;
        var current = dictionaries.FirstOrDefault(dictionary => dictionary is LightColors or DarkColors);

        if ((wantsDark && current is DarkColors) || (!wantsDark && current is LightColors))
        {
            return;
        }

        if (current is not null)
        {
            dictionaries.Remove(current);
        }

        dictionaries.Add(wantsDark ? new DarkColors() : new LightColors());
    }
}
