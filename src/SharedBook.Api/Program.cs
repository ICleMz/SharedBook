using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using SharedBook.Api.Endpoints;
using SharedBook.Api.ErrorHandling;
using SharedBook.Application;
using SharedBook.Infrastructure;
using SharedBook.Infrastructure.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Réglages communs fournis par Aspire : logs, traces, métriques, contrôles de santé.
builder.AddServiceDefaults();

// Les cas d'usage, puis la base de données et les services techniques dont ils ont besoin.
builder.Services.AddApplication();
builder.AddInfrastructure();

// Authentification : chaque requête porte un jeton d'accès émis par l'API elle-même (voir /auth).
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<AccessTokenOptions>>((bearer, accessTokens) =>
    {
        // Garde les noms standard des informations du jeton (« sub »), sans les renommer à la mode Microsoft.
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = accessTokens.Value.CreateValidationParameters();
    });

// Sécurisé par défaut : toute route exige un utilisateur connecté, sauf celles marquées AllowAnonymous.
// Oublier de protéger une nouvelle route est ainsi impossible.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Les erreurs deviennent des réponses « Problem Details », un format standard que l'app sait lire.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();

// Le champ « type » des contenus de réaction est accepté où qu'il soit dans le JSON, pas seulement en premier.
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.AllowOutOfOrderMetadataProperties = true);

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Description OpenAPI de l'API, servie sur /openapi/v1.json.
    app.MapOpenApi().AllowAnonymous();

    // En développement, la base est mise à jour automatiquement au démarrage.
    await app.Services.MigrateDatabaseAsync();

    // Les données de démonstration, si l'AppHost les demande (jamais dans les tests).
    if (app.Configuration.GetValue<bool>("DemoData:Enabled"))
    {
        await app.Services.SeedDemoDataAsync();
    }
}

// Pas de redirection automatique de http vers https : c'est déconseillé pour une API. Une app mobile ne suit pas
// toujours les redirections, et son jeton aurait déjà voyagé une fois en clair. En production, c'est l'entrée
// d'Azure qui imposera https ; en local, l'émulateur Android parle à l'API en http (voir l'app mobile).
app.UseAuthentication();
app.UseAuthorization();

// Points de contrôle de santé (/health et /alive), utilisés par Aspire.
app.MapDefaultEndpoints();

app.MapAuthenticationEndpoints();
app.MapUserEndpoints();
app.MapFriendEndpoints();
app.MapBookEndpoints();
app.MapReadingEndpoints();
app.MapReactionEndpoints();
app.MapVoiceEndpoints();

await app.RunAsync();
