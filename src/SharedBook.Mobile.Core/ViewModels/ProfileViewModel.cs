using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Mon profil. Pour l'instant : mon nom, mon code ami, et la déconnexion.</summary>
public sealed partial class ProfileViewModel(IApiClient api, SessionManager session) : ViewModelBase
{
    [ObservableProperty]
    public partial string DisplayName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FriendCode { get; set; } = string.Empty;

    public Task LoadAsync() => RunAsync(async () =>
    {
        var me = await api.GetMeAsync(CancellationToken.None);
        DisplayName = me.DisplayName;
        FriendCode = me.FriendCode;
    });

    /// <summary>Ferme la session de cet appareil ; l'app revient d'elle-même à l'écran de connexion.</summary>
    [RelayCommand]
    private Task SignOutAsync() => RunAsync(() => session.SignOutAsync(CancellationToken.None));
}
