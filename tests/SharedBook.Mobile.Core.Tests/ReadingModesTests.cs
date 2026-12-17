using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>Comment on annonce le prochain arrêt : en mots, et sans jamais dire ce que les amis ont ressenti.</summary>
public sealed class ReadingModesTests
{
    [Fact]
    public void NextStop_NamesTheFriendsWhoReacted() =>
        Assert.Equal(
            "Fin du chapitre 5 : Manon et Chloé y ont réagi.",
            ReadingModes.DescribeNextStop([Landmark(5, "Manon"), Landmark(5, "Chloé"), Landmark(5, "Manon"), Landmark(9, "Hugo")]));

    [Fact]
    public void NextStop_PutsVoiceNotesFirst() =>
        Assert.Equal(
            "Fin du chapitre 5 : Chloé y a laissé un vocal.",
            ReadingModes.DescribeNextStop([Landmark(5, "Manon"), Landmark(5, "Chloé", isVoice: true)]));

    [Fact]
    public void NextStop_NothingAhead_IsNull() =>
        Assert.Null(ReadingModes.DescribeNextStop([]));

    [Fact]
    public void LaterLandmarks_OneLinePerChapter_AfterTheNextStop()
    {
        var landmarks = ReadingModes.DescribeLaterLandmarks(
            [Landmark(5, "Manon"), Landmark(12, "Chloé"), Landmark(9, "Manon", isVoice: true), Landmark(9, "Manon")]);

        LandmarkItem[] expected = [new("Chapitre 9", "Manon (vocal)"), new("Chapitre 12", "Chloé")];
        Assert.Equal(expected, landmarks);
    }

    private static UpcomingReactionResponse Landmark(int chapter, string author, bool isVoice = false) =>
        new(Guid.NewGuid(), chapter, author, isVoice, Content: null, CreatedAt: null);
}
