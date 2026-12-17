using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Reactions;

/// <summary>
/// Ce qu'un lecteur voit d'une réaction placée plus loin que lui, selon son mode de lecture :
/// rien (Surprise), un repère sans contenu (Repères), ou tout (Tout voir).
/// </summary>
public sealed class ReactionDisclosureTests
{
    private const int ReactionChapter = 5;

    private readonly UserId _author = UserId.New();
    private readonly UserId _viewer = UserId.New();
    private readonly BookId _book = BookId.New();

    [Theory]
    [InlineData(ReadingMode.Surprise, ReactionDisclosure.Hidden)]
    [InlineData(ReadingMode.Landmarks, ReactionDisclosure.Landmark)]
    [InlineData(ReadingMode.Everything, ReactionDisclosure.Full)]
    public void FriendBehindTheReaction_SeesWhatTheirModeAllows(ReadingMode mode, ReactionDisclosure expected)
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = ReadingAt(lastFinishedChapter: 2, _viewer, _book, mode);

        Assert.Equal(expected, reaction.DisclosureTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Theory]
    [InlineData(ReadingMode.Surprise)]
    [InlineData(ReadingMode.Landmarks)]
    [InlineData(ReadingMode.Everything)]
    public void FinishedChapter_UnlocksTheContent_WhateverTheMode(ReadingMode mode)
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = ReadingAt(lastFinishedChapter: ReactionChapter, _viewer, _book, mode);

        Assert.Equal(ReactionDisclosure.Full, reaction.DisclosureTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Theory]
    [InlineData(ReadingMode.Landmarks)]
    [InlineData(ReadingMode.Everything)]
    public void NonFriend_SeesNothing_WhateverTheMode(ReadingMode mode)
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = ReadingAt(lastFinishedChapter: 2, _viewer, _book, mode);

        Assert.Equal(ReactionDisclosure.Hidden, reaction.DisclosureTo(_viewer, viewerReading, viewerIsFriendOfAuthor: false));
    }

    [Theory]
    [InlineData(ReadingMode.Landmarks)]
    [InlineData(ReadingMode.Everything)]
    public void PrivateReaction_LeavesNoLandmark(ReadingMode mode)
    {
        var reaction = CreateReaction(ReactionVisibility.Private);
        var viewerReading = ReadingAt(lastFinishedChapter: 2, _viewer, _book, mode);

        Assert.Equal(ReactionDisclosure.Hidden, reaction.DisclosureTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void FriendWhoHasNotStartedTheBook_SeesNothing()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);

        Assert.Equal(ReactionDisclosure.Hidden, reaction.DisclosureTo(_viewer, viewerReading: null, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void BackToSurprise_HidesTheLandmarksAgain()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = ReadingAt(lastFinishedChapter: 2, _viewer, _book, ReadingMode.Everything);

        viewerReading.ChangeMode(ReadingMode.Surprise);

        Assert.Equal(ReactionDisclosure.Hidden, reaction.DisclosureTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void IsVisibleTo_MeansTheContentIsShown()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var landmarksReading = ReadingAt(lastFinishedChapter: 2, _viewer, _book, ReadingMode.Landmarks);

        // Un repère n'est pas une réaction visible : son contenu reste caché.
        Assert.False(reaction.IsVisibleTo(_viewer, landmarksReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void IsVoice_OnlyForVoiceNotes()
    {
        var authorReading = ReadingAt(ReactionChapter - 1, _author, _book);

        var voice = Reaction.Create(authorReading, ReactionChapter, new VoiceContent(TimeSpan.FromSeconds(40)), ReactionVisibility.Friends, Now);
        var text = Reaction.Create(authorReading, ReactionChapter, new TextContent("Non !"), ReactionVisibility.Friends, Now);

        Assert.True(voice.IsVoice);
        Assert.False(text.IsVoice);
    }

    // L'auteur est au chapitre 5 (il a terminé le 4) et y réagit.
    private Reaction CreateReaction(ReactionVisibility visibility) =>
        Reaction.Create(
            ReadingAt(ReactionChapter - 1, _author, _book),
            ReactionChapter,
            new EmotionContent(Emotion.Shock),
            visibility,
            Now);
}
