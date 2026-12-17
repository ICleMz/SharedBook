using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Friends;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;

namespace SharedBook.Mobile.Core.ViewModels;

public sealed record FriendItem(Guid UserId, string DisplayName, string Detail)
{
    public string Initial => DisplayName.Length > 0 ? DisplayName[..1].ToUpperInvariant() : "?";
}

/// <summary>Mes amis : mon code à partager, les demandes reçues, mes amis.</summary>
public sealed partial class FriendsViewModel(IApiClient api, IShareService share) : ViewModelBase
{
    public ObservableCollection<FriendItem> IncomingRequests { get; } = [];

    public ObservableCollection<FriendItem> Friends { get; } = [];

    public ObservableCollection<FriendItem> OutgoingRequests { get; } = [];

    [ObservableProperty]
    public partial string FriendCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CodeInput { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    [ObservableProperty]
    public partial bool HasIncomingRequests { get; set; }

    [ObservableProperty]
    public partial bool HasOutgoingRequests { get; set; }

    [ObservableProperty]
    public partial string FriendsTitle { get; set; } = "Mes amis";

    public Task LoadAsync() => RunAsync(async () =>
    {
        StatusMessage = null;
        FriendCode = (await api.GetMeAsync(CancellationToken.None)).FriendCode;
        await ReloadFriendsAsync();
    });

    [RelayCommand]
    private Task SendRequestAsync() => RunAsync(async () =>
    {
        var sent = await api.SendFriendRequestAsync(CodeInput, CancellationToken.None);
        StatusMessage = sent.AreNowFriends
            ? $"{sent.DisplayName} et toi êtes maintenant amis."
            : $"Demande envoyée à {sent.DisplayName}.";
        CodeInput = string.Empty;
        await ReloadFriendsAsync();
    });

    [RelayCommand]
    private Task AcceptAsync(FriendItem requester) => RunAsync(async () =>
    {
        await api.AcceptFriendRequestAsync(requester.UserId, CancellationToken.None);
        StatusMessage = $"{requester.DisplayName} et toi êtes maintenant amis.";
        await ReloadFriendsAsync();
    });

    [RelayCommand]
    private Task DeclineAsync(FriendItem requester) => RunAsync(async () =>
    {
        await api.RemoveFriendAsync(requester.UserId, CancellationToken.None);
        await ReloadFriendsAsync();
    });

    [RelayCommand]
    private Task ShareCodeAsync() =>
        share.ShareTextAsync("Mon code ami SharedBook", $"Ajoute-moi sur SharedBook avec mon code ami : {FriendCode}");

    private async Task ReloadFriendsAsync()
    {
        var friends = await api.GetFriendsAsync(CancellationToken.None);

        Replace(IncomingRequests, friends.IncomingRequests.Select(friend => ToItem(friend, "veut devenir ton ami")));
        Replace(OutgoingRequests, friends.OutgoingRequests.Select(friend => ToItem(friend, "n'a pas encore répondu")));
        Replace(Friends, friends.Friends.Select(friend => ToItem(friend, "Ami sur SharedBook")));

        HasIncomingRequests = IncomingRequests.Count > 0;
        HasOutgoingRequests = OutgoingRequests.Count > 0;
        FriendsTitle = Friends.Count == 0 ? "Mes amis" : $"Mes amis · {Friends.Count}";
    }

    private static FriendItem ToItem(FriendResponse friend, string detail) => new(friend.UserId, friend.DisplayName, detail);

    private static void Replace(ObservableCollection<FriendItem> collection, IEnumerable<FriendItem> items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
