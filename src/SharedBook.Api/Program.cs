var builder = WebApplication.CreateBuilder(args);

// Réglages communs fournis par Aspire : logs, traces, métriques, contrôles de santé.
builder.AddServiceDefaults();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Description OpenAPI de l'API, servie sur /openapi/v1.json.
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Points de contrôle de santé (/health et /alive), utilisés par Aspire.
app.MapDefaultEndpoints();

app.Run();
