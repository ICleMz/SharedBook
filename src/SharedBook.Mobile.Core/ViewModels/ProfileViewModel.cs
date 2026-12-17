using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Mon profil : mon nom, mon code ami, le mode de lecture de mes prochains livres, et la déconnexion.</summary>
public sealed partial class ProfileViewModel(IApiClient api, SessionManager session) : ViewModelBase
{
    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FriendCode { get; set; } = string.Empty;

    public IReadOnlyList<ReadingModeOption> ModeOptions { get; } = ReadingModes.CreateOptions(ReadingMode.Landmarks);

    [ObservableProperty]
    public partial string ModeDescription { get; set; } = ReadingModes.DescriptionFor(ReadingMode.Landmarks);

    public Task LoadAsync() => RunAsync(async () =>
    {
        var me = await api.GetMeAsync(CancellationToken.None);
        DisplayName = me.DisplayName;
        FriendCode = me.FriendCode;
        ApplyMode(me.DefaultReadingMode);
    });

    /// <summary>Le mode des prochains livres. Ceux déjà commencés gardent le leur.</summary>
    [RelayCommand]
    private Task SelectDefaultModeAsync(ReadingModeOption option) => RunAsync(async () =>
    {
        await api.ChangeDefaultReadingModeAsync(option.Mode, CancellationToken.None);
        ApplyMode(option.Mode);
    });

    /// <summary>Ferme la session de cet appareil ; l'app revient d'elle-même à l'écran de connexion.</summary>
    [RelayCommand]
    private Task SignOutAsync() => RunAsync(() => session.SignOutAsync(CancellationToken.None));

    private void ApplyMode(ReadingMode mode)
    {
        ReadingModes.Select(ModeOptions, mode);
        ModeDescription = ReadingModes.DescriptionFor(mode);
    }
}
