using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SharedBook.Application.Accounts;
using SharedBook.Application.Books;
using SharedBook.Application.Friendships;
using SharedBook.Application.Reactions;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;

namespace SharedBook.Application;

/// <summary>Enregistre les cas d'usage dans l'application.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // L'horloge du système. Les tests la remplacent par une horloge arrêtée.
        services.TryAddSingleton(TimeProvider.System);

        // Une instance par requête HTTP (« scoped »), comme le DbContext qu'ils utilisent.
        // La liste est écrite à la main : pas de magie, on voit d'un coup d'œil ce que l'application sait faire.
        services.AddScoped<SignInHandler>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<SignOutHandler>();
        services.AddScoped<GetCurrentUserHandler>();
        services.AddScoped<ChangeDefaultReadingModeHandler>();

        services.AddScoped<SendFriendRequestHandler>();
        services.AddScoped<AcceptFriendRequestHandler>();
        services.AddScoped<RemoveFriendHandler>();
        services.AddScoped<GetFriendsHandler>();

        services.AddScoped<SearchCatalogHandler>();
        services.AddScoped<AddBookHandler>();
        services.AddScoped<GetBookHandler>();

        services.AddScoped<StartReadingHandler>();
        services.AddScoped<GetReadingHandler>();
        services.AddScoped<GetMyReadingsHandler>();
        services.AddScoped<FinishChapterHandler>();
        services.AddScoped<FinishBookHandler>();
        services.AddScoped<ChangeReadingModeHandler>();
        services.AddScoped<RateBookHandler>();
        services.AddScoped<GetBookRatingsHandler>();
        services.AddScoped<PostReactionHandler>();
        services.AddScoped<GetChapterReactionsHandler>();
        services.AddScoped<GetUpcomingReactionsHandler>();
        services.AddScoped<AudibleVoices>();
        services.AddScoped<PostVoiceReactionHandler>();
        services.AddScoped<GetVoiceRecordingHandler>();
        services.AddScoped<MarkVoiceListenedHandler>();

        return services;
    }
}
