using SharedBook.Application;
using SharedBook.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Réglages communs fournis par Aspire : logs, traces, métriques, contrôles de santé.
builder.AddServiceDefaults();

// Les cas d'usage, puis la base de données et les services techniques dont ils ont besoin.
builder.Services.AddApplication();
builder.AddInfrastructure();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Description OpenAPI de l'API, servie sur /openapi/v1.json.
    app.MapOpenApi();

    // En développement, la base est mise à jour automatiquement au démarrage.
    await app.Services.MigrateDatabaseAsync();
}

app.UseHttpsRedirection();

// Points de contrôle de santé (/health et /alive), utilisés par Aspire.
app.MapDefaultEndpoints();

await app.RunAsync();
