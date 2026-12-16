using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Application.Reactions;
using SharedBook.Application.Readings;
using SharedBook.Domain.Books;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.UseCases;

/// <summary>
/// Le moment magique de SharedBook, de bout en bout avec SQL Server :
/// on termine un chapitre, et les réactions de ses amis apparaissent.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ChapterReactionsTests(SqlServerFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FinishingAChapter_RevealsFriendsReactions()
    {
        // Léa et Manon sont amies. Chloé a envoyé une demande à Léa, qui ne l'a pas encore acceptée.
        var lea = User.Create("Léa");
        var manon = User.Create("Manon");
        var chloe = User.Create("Chloé");
        var book = Book.Create("Les Misérables", ["Victor Hugo"]);
        await database.SaveAsync(
            lea, manon, chloe, book,
            AcceptedFriendship(lea, manon),
            Friendship.Request(chloe.Id, lea.Id, Now));

        // Toutes trois commencent le livre ; Manon et Chloé réagissent au chapitre 1.
        await StartReadingAsync(lea, book);
        await StartReadingAsync(manon, book);
        await StartReadingAsync(chloe, book);
        var manonsReaction = await PostAsync(manon, book, new TextContent("Quel début !"), ReactionVisibility.Friends);
        await PostAsync(manon, book, new TextContent("Note pour moi-même"), ReactionVisibility.Private);
        await PostAsync(chloe, book, new EmotionContent(Emotion.Love), ReactionVisibility.Friends);

        // Tant que Léa n'a pas terminé le chapitre 1, elle ne voit rien.
        Assert.Empty(await GetReactionsAsync(lea, book, chapter: 1));

        // Elle le termine : la réaction de Manon apparaît. Ni sa note privée, ni la réaction de Chloé.
        await database.RunAsync<FinishChapterHandler>(
            handler => handler.HandleAsync(new FinishChapterCommand(lea.Id, book.Id, Chapter: 1), Cancellation));

        var shown = Assert.Single(await GetReactionsAsync(lea, book, chapter: 1));
        Assert.Equal(manonsReaction, shown.Id);
        Assert.Equal("Manon", shown.AuthorName);
        Assert.Equal(new TextContent("Quel début !"), shown.Content);
    }

    [Fact]
    public async Task Friendship_WorksInBothDirections()
    {
        // Léa a envoyé la demande, Manon l'a acceptée : chacune voit les réactions de l'autre.
        var lea = User.Create("Léa");
        var manon = User.Create("Manon");
        var book = Book.Create("Bel-Ami", ["Guy de Maupassant"]);
        await database.SaveAsync(lea, manon, book, AcceptedFriendship(lea, manon));

        await StartReadingAsync(lea, book);
        await StartReadingAsync(manon, book);
        var leasReaction = await PostAsync(lea, book, new EmotionContent(Emotion.Laugh), ReactionVisibility.Friends);
        var manonsReaction = await PostAsync(manon, book, new EmotionContent(Emotion.Shock), ReactionVisibility.Friends);
        await FinishBookAsync(lea, book);
        await FinishBookAsync(manon, book);

        Assert.Contains(await GetReactionsAsync(manon, book, chapter: 1), reaction => reaction.Id == leasReaction);
        Assert.Contains(await GetReactionsAsync(lea, book, chapter: 1), reaction => reaction.Id == manonsReaction);
    }

    private static Friendship AcceptedFriendship(User requester, User addressee)
    {
        var friendship = Friendship.Request(requester.Id, addressee.Id, Now);
        friendship.Accept(addressee.Id, Now);
        return friendship;
    }

    private Task<ReadingId> StartReadingAsync(User reader, Book book) =>
        database.RunAsync<StartReadingHandler, ReadingId>(
            handler => handler.HandleAsync(new StartReadingCommand(reader.Id, book.Id), Cancellation));

    private Task FinishBookAsync(User reader, Book book) =>
        database.RunAsync<FinishBookHandler>(
            handler => handler.HandleAsync(new FinishBookCommand(reader.Id, book.Id), Cancellation));

    /// <summary>Publie une réaction au chapitre 1.</summary>
    private Task<ReactionId> PostAsync(User author, Book book, ReactionContent content, ReactionVisibility visibility) =>
        database.RunAsync<PostReactionHandler, ReactionId>(
            handler => handler.HandleAsync(
                new PostReactionCommand(author.Id, book.Id, Chapter: 1, content, visibility),
                Cancellation));

    private Task<IReadOnlyList<ChapterReaction>> GetReactionsAsync(User viewer, Book book, int chapter) =>
        database.RunAsync<GetChapterReactionsHandler, IReadOnlyList<ChapterReaction>>(
            handler => handler.HandleAsync(new GetChapterReactionsQuery(viewer.Id, book.Id, chapter), Cancellation));
}
