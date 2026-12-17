using Microsoft.EntityFrameworkCore;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Books;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using SharedBook.Infrastructure.Authentication;

namespace SharedBook.Infrastructure.Persistence;

/// <summary>
/// Des données de démonstration, pour essayer l'app en local dès le premier lancement :
/// quatre lecteurs, trois livres, des amitiés et des réactions, de quoi vivre le moment magique.
/// Elles ne sont chargées que si « DemoData:Enabled » vaut true (l'AppHost l'active), jamais en production ni dans les tests.
/// </summary>
/// <remarks>
/// Tout passe par le Domain, comme dans l'app : une réaction n'est créée qu'au chapitre où en est son auteur.
/// On se connecte ensuite avec la connexion de développement, sous le nom de Léa, Manon, Chloé ou Hugo.
/// </remarks>
internal static class DemoData
{
    public static async Task SeedAsync(SharedBookDbContext dbContext, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Déjà chargées lors d'un lancement précédent ? On ne touche à rien.
        if (await dbContext.ExternalLogins.AnyAsync(login => login.Provider == LoginProvider.Development, cancellationToken))
        {
            return;
        }

        var lea = User.Create("Léa");
        var manon = User.Create("Manon");
        var chloe = User.Create("Chloé");
        var hugo = User.Create("Hugo");
        foreach (var user in new[] { lea, manon, chloe, hugo })
        {
            dbContext.Add(user);
            dbContext.Add(ExternalLogin.Link(
                user.Id, LoginProvider.Development, DevelopmentIdTokenValidator.SubjectFor(user.DisplayName), now));
        }

        // Les vraies œuvres d'Open Library : un lecteur qui ajoute n'importe quelle édition de ces livres
        // rejoint Léa, Manon et Chloé, et découvre leurs réactions.
        var miserables = Book.Create(
            "Les Misérables",
            ["Victor Hugo"],
            summary: "Jean Valjean, ancien forçat, tente de se racheter dans une France du XIXe siècle traversée par la misère et les révoltes.",
            workKey: WorkKey.Parse("OL1063588W"));
        var belAmi = Book.Create(
            "Bel-Ami",
            ["Guy de Maupassant"],
            summary: "L'ascension sans scrupules de Georges Duroy dans le Paris de la presse et du pouvoir.",
            workKey: WorkKey.Parse("OL93842W"));
        var stranger = Book.Create(
            "L'Étranger",
            ["Albert Camus"],
            summary: "Meursault, un employé de bureau à Alger, traverse les événements avec une indifférence qui finit par le perdre.",
            workKey: WorkKey.Parse("OL1230613W"));
        dbContext.AddRange(miserables, belAmi, stranger);

        // Léa est amie avec Manon et Chloé, qui sont aussi amies entre elles. Hugo attend la réponse de Léa.
        dbContext.AddRange(
            AcceptedFriendship(lea, manon, now.AddMonths(-6)),
            AcceptedFriendship(chloe, lea, now.AddMonths(-3)),
            AcceptedFriendship(manon, chloe, now.AddMonths(-5)),
            Friendship.Request(hugo.Id, lea.Id, now.AddDays(-1)));

        // Léa lit le chapitre 8 des Misérables : Manon et Chloé y ont réagi, le moment magique l'attend.
        var leasMiserables = Reading.Start(lea.Id, miserables.Id, now.AddDays(-20));
        leasMiserables.FinishChapter(7);
        var leasBelAmi = Reading.Start(lea.Id, belAmi.Id, now.AddDays(-5));
        leasBelAmi.FinishChapter(2);
        var leasStranger = Reading.Start(lea.Id, stranger.Id, now.AddMonths(-2));
        leasStranger.FinishBook(now.AddMonths(-1));
        leasStranger.Rate(Rating.Of(4));
        dbContext.AddRange(leasMiserables, leasBelAmi, leasStranger);

        // L'Étranger, Manon et Chloé l'avaient lu avant SharedBook. Avec la note de Léa, cela fait trois notes :
        // assez pour afficher la moyenne (4,0).
        foreach (var (reader, stars) in new[] { (manon, 5), (chloe, 3) })
        {
            var alreadyRead = Reading.AlreadyRead(reader.Id, stranger.Id, now.AddMonths(-3));
            alreadyRead.Rate(Rating.Of(stars));
            dbContext.Add(alreadyRead);
        }

        // Manon a lu les Misérables il y a neuf mois, en réagissant au fil des chapitres.
        var manonsStart = now.AddMonths(-9);
        var manonsReading = Reading.Start(manon.Id, miserables.Id, manonsStart);
        dbContext.AddRange(ReactAlong(
            manonsReading,
            manonsStart,
            (6, new EmotionContent(Emotion.Love)),
            (7, new TextContent("Je ne m'attendais pas du tout à ça !")),
            (8, new TextContent("Fantine… Je n'étais pas prête pour ça.")),
            (8, new EmotionContent(Emotion.Love)),
            (11, new TextContent("Ce chapitre est d'une tension folle."))));
        manonsReading.FinishChapter(14);
        dbContext.Add(manonsReading);

        // Chloé l'a terminé il y a deux semaines.
        var chloesStart = now.AddMonths(-1);
        var chloesReading = Reading.Start(chloe.Id, miserables.Id, chloesStart);
        dbContext.AddRange(ReactAlong(
            chloesReading,
            chloesStart,
            (7, new EmotionContent(Emotion.Shock)),
            (8, new TextContent("Ce chapitre m'a brisé le cœur.")),
            (10, new EmotionContent(Emotion.Laugh))));
        chloesReading.FinishBook(now.AddDays(-14));
        chloesReading.Rate(Rating.Of(5));
        dbContext.Add(chloesReading);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Friendship AcceptedFriendship(User requester, User addressee, DateTimeOffset at)
    {
        var friendship = Friendship.Request(requester.Id, addressee.Id, at);
        friendship.Accept(addressee.Id, at.AddHours(2));
        return friendship;
    }

    /// <summary>Fait avancer la lecture jusqu'au chapitre de chaque réaction, comme au fil d'une vraie lecture.</summary>
    private static List<Reaction> ReactAlong(
        Reading reading,
        DateTimeOffset start,
        params (int Chapter, ReactionContent Content)[] reactions)
    {
        List<Reaction> created = [];
        foreach (var (chapter, content) in reactions)
        {
            if (reading.CurrentChapter < chapter)
            {
                reading.FinishChapter(chapter - 1);
            }

            created.Add(Reaction.Create(reading, chapter, content, ReactionVisibility.Friends, start.AddDays(chapter)));
        }

        return created;
    }
}
