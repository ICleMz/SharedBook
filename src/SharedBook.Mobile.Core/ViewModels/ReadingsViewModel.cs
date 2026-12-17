using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>L'écran d'accueil, « Mes lectures » : les livres en cours, puis les livres terminés.</summary>
public sealed partial class ReadingsViewModel(IApiClient api, INavigator navigator) : ViewModelBase
{
    public ObservableCollection<ReadingCard> InProgress { get; } = [];

    public ObservableCollection<ReadingCard> Finished { get; } = [];

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Bonjour";

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    [ObservableProperty]
    public partial bool HasInProgress { get; set; }

    [ObservableProperty]
    public partial bool HasFinished { get; set; }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var me = await api.GetMeAsync(CancellationToken.None);
        var readings = await api.GetMyReadingsAsync(CancellationToken.None);

        Greeting = $"Bonjour {me.DisplayName}";
        Replace(InProgress, readings.Where(reading => reading.FinishedAt is null).Select(ReadingCard.From));
        Replace(Finished, readings.Where(reading => reading.FinishedAt is not null).Select(ReadingCard.From));
        IsEmpty = readings.Count == 0;
        HasInProgress = InProgress.Count > 0;
        HasFinished = Finished.Count > 0;
    });

    [RelayCommand]
    private Task OpenBookAsync(ReadingCard card) =>
        navigator.GoToAsync(Routes.Book, new Dictionary<string, object> { [Routes.BookIdParameter] = card.BookId });

    [RelayCommand]
    private Task AddBookAsync() => navigator.GoToAsync(Routes.AddBook);

    private static void Replace<T>(ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
