// L'AppHost décrit l'application complète : ce qu'il faut lancer en local et comment les morceaux se connectent.
var builder = DistributedApplication.CreateBuilder(args);

// SQL Server tourne dans un conteneur Docker. Ses données sont gardées dans un volume :
// elles survivent à l'arrêt de l'AppHost. Le mot de passe est généré une fois et gardé sur la machine, hors du dépôt.
var sqlServer = builder.AddSqlServer("sql")
    .WithDataVolume();

// Le nom doit correspondre à DependencyInjection.DatabaseName dans l'Infrastructure.
var database = sqlServer.AddDatabase("sharedbook");

// Les fichiers audio des vocaux : Azure Blob Storage, remplacé en local par son émulateur (Azurite) dans un conteneur.
// Comme pour SQL Server, un volume garde les vocaux entre deux lancements.
// Le nom doit correspondre à DependencyInjection.VoicesContainerName dans l'Infrastructure.
var voices = builder.AddAzureStorage("storage")
    .RunAsEmulator(emulator => emulator.WithDataVolume())
    .AddBlobContainer("voices");

// La clé secrète qui signe les jetons de l'API. Générée au premier lancement, puis gardée sur la machine,
// hors du dépôt (~/.aspire/secrets) grâce à persist : les jetons restent valables d'un lancement à l'autre.
var accessTokenSigningKey = builder.AddParameter(
    "access-token-signing-key",
    new GenerateParameterDefault { MinLength = 64, Special = false },
    secret: true,
    persist: true);

// WithReference transmet la chaîne de connexion à l'API ; WaitFor attend que la base soit prête avant de la démarrer.
builder.AddDotnetProject("api", "../SharedBook.Api/SharedBook.Api.csproj")
    .WithReference(database)
    .WithReference(voices)
    .WithEnvironment("Authentication__AccessTokens__SigningKey", accessTokenSigningKey)
    // Des lecteurs, des livres et des réactions de démonstration, pour essayer l'app tout de suite.
    .WithEnvironment("DemoData__Enabled", "true")
    .WaitFor(database)
    .WaitFor(voices);

builder.Build().Run();
