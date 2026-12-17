using SharedBook.Domain.Common;
using SharedBook.Domain.Readings;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Readings;

// Convention de nommage : Méthode_Situation_RésultatAttendu.
// Le nom doit suffire à comprendre ce qui casse quand le test échoue.
public sealed class ReadingTests
{
    [Fact]
    public void NewReading_StartsAtChapterOne()
    {
        var reading = ReadingAt(lastFinishedChapter: 0);

        Assert.Equal(0, reading.LastFinishedChapter);
        Assert.Equal(1, reading.CurrentChapter);
        Assert.False(reading.IsFinished);
    }

    [Fact]
    public void NewReading_ShowsLandmarksByDefault() =>
        Assert.Equal(ReadingMode.Landmarks, ReadingAt(lastFinishedChapter: 0).Mode);

    [Fact]
    public void Start_WithAMode_KeepsIt() =>
        Assert.Equal(ReadingMode.Surprise, ReadingAt(lastFinishedChapter: 0, mode: ReadingMode.Surprise).Mode);

    [Fact]
    public void ChangeMode_UpdatesIt_EvenOnceTheBookIsFinished()
    {
        var reading = FinishedReading();

        reading.ChangeMode(ReadingMode.Everything);

        Assert.Equal(ReadingMode.Everything, reading.Mode);
    }

    [Fact]
    public void ChangeMode_UnknownMode_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReadingAt(lastFinishedChapter: 0).ChangeMode((ReadingMode)42));

    [Fact]
    public void FinishChapter_MovesToNextChapter()
    {
        var reading = ReadingAt(lastFinishedChapter: 0);

        reading.FinishChapter(1);

        Assert.Equal(1, reading.LastFinishedChapter);
        Assert.Equal(2, reading.CurrentChapter);
    }

    [Fact]
    public void FinishChapter_CanSkipSeveralChapters()
    {
        var reading = ReadingAt(lastFinishedChapter: 3);

        reading.FinishChapter(7);

        Assert.Equal(7, reading.LastFinishedChapter);
    }

    [Theory]
    [InlineData(5)] // le même chapitre
    [InlineData(2)] // un chapitre précédent
    public void FinishChapter_AlreadyFinishedChapter_Throws(int chapter)
    {
        var reading = ReadingAt(lastFinishedChapter: 5);

        Assert.Throws<DomainException>(() => reading.FinishChapter(chapter));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FinishChapter_ChapterBelowOne_Throws(int chapter)
    {
        var reading = ReadingAt(lastFinishedChapter: 0);

        Assert.Throws<DomainException>(() => reading.FinishChapter(chapter));
    }

    [Fact]
    public void FinishBook_MarksReadingAsFinished()
    {
        var reading = ReadingAt(lastFinishedChapter: 12);

        reading.FinishBook(Now);

        Assert.True(reading.IsFinished);
        Assert.Equal(Now, reading.FinishedAt);
    }

    [Fact]
    public void FinishedReading_CannotMoveAnymore()
    {
        var reading = FinishedReading();

        Assert.Throws<DomainException>(() => reading.FinishChapter(30));
        Assert.Throws<DomainException>(() => reading.FinishBook(Now));
    }

    [Theory]
    [InlineData(4, true)]  // un chapitre déjà terminé
    [InlineData(5, true)]  // le dernier chapitre terminé
    [InlineData(6, false)] // le chapitre en cours : pas encore terminé
    [InlineData(9, false)] // un chapitre plus loin
    public void HasFinishedChapter_DependsOnLastFinishedChapter(int chapter, bool expected)
    {
        var reading = ReadingAt(lastFinishedChapter: 5);

        Assert.Equal(expected, reading.HasFinishedChapter(chapter));
    }

    [Fact]
    public void HasFinishedChapter_FinishedBook_UnlocksEveryChapter()
    {
        var reading = FinishedReading();

        Assert.True(reading.HasFinishedChapter(500));
    }

    [Theory]
    [InlineData(6, true)]  // le chapitre en cours
    [InlineData(5, true)]  // le chapitre qu'on vient de terminer, pour réagir à sa fin
    [InlineData(4, false)] // plus loin en arrière : risque de spoil
    [InlineData(7, false)] // un chapitre pas encore commencé
    public void CanReactAt_OnlyCurrentOrJustFinishedChapter(int chapter, bool expected)
    {
        var reading = ReadingAt(lastFinishedChapter: 5);

        Assert.Equal(expected, reading.CanReactAt(chapter));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)] // le « chapitre 0 » n'existe pas
    public void CanReactAt_BeforeFinishingAnyChapter_OnlyChapterOne(int chapter, bool expected)
    {
        var reading = ReadingAt(lastFinishedChapter: 0);

        Assert.Equal(expected, reading.CanReactAt(chapter));
    }
}
