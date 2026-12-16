// L'AppHost décrit l'application complète : ce qu'il faut lancer en local et comment les morceaux se connectent.
var builder = DistributedApplication.CreateBuilder(args);

// SQL Server tourne dans un conteneur Docker. Ses données sont gardées dans un volume :
// elles survivent à l'arrêt de l'AppHost. Le mot de passe est généré une fois et gardé dans les secrets utilisateur.
var sqlServer = builder.AddSqlServer("sql")
    .WithDataVolume();

// Le nom doit correspondre à DependencyInjection.DatabaseName dans l'Infrastructure.
var database = sqlServer.AddDatabase("sharedbook");

// WithReference transmet la chaîne de connexion à l'API ; WaitFor attend que la base soit prête avant de la démarrer.
builder.AddDotnetProject("api", "../SharedBook.Api/SharedBook.Api.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
