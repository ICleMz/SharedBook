// L'AppHost décrit l'application complète : ce qu'il faut lancer en local et comment les morceaux se connectent.
// Pour l'instant, seulement l'API. SQL Server et le stockage des vocaux (Azurite) viendront s'ajouter ici.
var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("api", "../SharedBook.Api/SharedBook.Api.csproj");

builder.Build().Run();
