using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Tests;

/// <summary>Données et raccourcis partagés par les tests, pour que chaque test ne montre que ce qui compte.</summary>
internal static class TestData
{
    /// <summary>Un instant fixe : un test ne doit jamais dépendre de l'heure à laquelle il tourne.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Crée une lecture dont le dernier chapitre terminé est <paramref name="lastFinishedChapter"/>.</summary>
    public static Reading ReadingAt(
        int lastFinishedChapter,
        UserId? userId = null,
        BookId? bookId = null,
        ReadingMode mode = ReadingMode.Landmarks)
    {
        var reading = Reading.Start(userId ?? UserId.New(), bookId ?? BookId.New(), Now, mode);
        if (lastFinishedChapter > 0)
        {
            reading.FinishChapter(lastFinishedChapter);
        }

        return reading;
    }

    /// <summary>Crée une lecture terminée.</summary>
    public static Reading FinishedReading(UserId? userId = null, BookId? bookId = null)
    {
        var reading = Reading.Start(userId ?? UserId.New(), bookId ?? BookId.New(), Now);
        reading.FinishBook(Now);
        return reading;
    }
}
