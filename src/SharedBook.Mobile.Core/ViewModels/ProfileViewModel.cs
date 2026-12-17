using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Appearance;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>
/// Mon profil : mon nom, mon code ami, le mode de lecture de mes prochains livres, l'apparence de l'app, et la déconnexion.
/// </summary>
public sealed partial class ProfileViewModel : ViewModelBase
{
    private readonly IApiClient _api;
    private readonly SessionManager _session;
    private readonly IThemeService _theme;

    public ProfileViewModel(IApiClient api, SessionManager session, IThemeService theme)
    {
        _api = api;
        _session = session;
        _theme = theme;
        ShowTheme(theme.Choice);
    }

    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FriendCode { get; set; } = string.Empty;

    public IReadOnlyList<ReadingModeOption> ModeOptions { get; } = ReadingModes.CreateOptions(ReadingMode.Landmarks);

    [ObservableProperty]
    public partial string ModeDescription { get; set; } = ReadingModes.DescriptionFor(ReadingMode.Landmarks);

    public IReadOnlyList<ThemeOption> ThemeOptions { get; } = ThemeOption.CreateAll();

    [ObservableProperty]
    public partial string ThemeDescription { get; set; } = string.Empty;

    public Task LoadAsync() => RunAsync(async () =>
    {
        var me = await _api.GetMeAsync(CancellationToken.None);
        DisplayName = me.DisplayName;
        FriendCode = me.FriendCode;
        ApplyMode(me.DefaultReadingMode);
    });

    /// <summary>Le mode des prochains livres. Ceux déjà commencés gardent le leur.</summary>
    [RelayCommand]
    private Task SelectDefaultModeAsync(ReadingModeOption option) => RunAsync(async () =>
    {
        await _api.ChangeDefaultReadingModeAsync(option.Mode, CancellationToken.None);
        ApplyMode(option.Mode);
    });

    /// <summary>L'apparence change tout de suite, sans redémarrer, et reste choisie pour les prochains lancements.</summary>
    [RelayCommand]
    private void SelectTheme(ThemeOption option)
    {
        _theme.Apply(option.Choice);
        ShowTheme(option.Choice);
    }

    /// <summary>Ferme la session de cet appareil ; l'app revient d'elle-même à l'écran de connexion.</summary>
    [RelayCommand]
    private Task SignOutAsync() => RunAsync(() => _session.SignOutAsync(CancellationToken.None));

    private void ApplyMode(ReadingMode mode)
    {
        ReadingModes.Select(ModeOptions, mode);
        ModeDescription = ReadingModes.DescriptionFor(mode);
    }

    private void ShowTheme(ThemeChoice choice)
    {
        foreach (var option in ThemeOptions)
        {
            option.IsSelected = option.Choice == choice;
        }

        ThemeDescription = ThemeOption.DescriptionFor(choice);
    }
}
