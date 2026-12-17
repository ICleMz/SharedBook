using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Tests;

/// <summary>Données et raccourcis partagés par les tests, pour que chaque test ne montre que ce qui compte.</summary>
internal static class TestData
{
    /// <summary>Un instant fixe : un test ne doit jamais dépendre de l'heure à laquelle il tourne.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Annulé par xUnit si le test est interrompu.</summary>
    public static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Crée une lecture dont le dernier chapitre terminé est <paramref name="lastFinishedChapter"/>.</summary>
    public static Reading ReadingAt(
        UserId readerId,
        BookId bookId,
        int lastFinishedChapter,
        ReadingMode mode = ReadingMode.Landmarks)
    {
        var reading = Reading.Start(readerId, bookId, Now, mode);
        if (lastFinishedChapter > 0)
        {
            reading.FinishChapter(lastFinishedChapter);
        }

        return reading;
    }
}
