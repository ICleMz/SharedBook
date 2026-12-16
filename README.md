# SharedBook

[![CI](https://github.com/ICleMz/SharedBook/actions/workflows/ci.yml/badge.svg)](https://github.com/ICleMz/SharedBook/actions/workflows/ci.yml)

Lire chacun à son rythme, et retrouver les réactions de ses amis au bon chapitre.

Chacun lit un livre quand il veut (papier, liseuse ou audio) et laisse des réactions (emoji, texte, vocal) au chapitre où il en est. Quand un ami termine ce chapitre, il découvre ce que les autres ont ressenti au même moment de l'histoire, même s'ils l'ont lu des mois plus tôt.

> Projet en cours de construction.

## Documentation

- [Vision produit](docs/vision.md) : le concept, les principes et le périmètre.
- [Architecture technique](docs/architecture.md) : les choix techniques et leurs raisons.

## Stack

- **.NET 11** et **C#**
- **.NET MAUI** pour l'app mobile (iPhone en priorité)
- **ASP.NET Core** et **Clean Architecture** pour l'API
- **SQL Server** et **Entity Framework Core**
- **Aspire** pour le développement local
- **xUnit** pour les tests

## Structure

```
src/
  SharedBook.Domain/           entités et règles métier
  SharedBook.Application/      cas d'usage
  SharedBook.Infrastructure/   base de données, stockage, services externes
  SharedBook.Api/              API HTTP
  SharedBook.Contracts/        objets partagés entre l'API et l'app
  SharedBook.Mobile/           app .NET MAUI
  SharedBook.AppHost/          Aspire : lancement local
  SharedBook.ServiceDefaults/  Aspire : logs, santé, configuration commune
tests/
  SharedBook.Domain.Tests/
  SharedBook.Application.Tests/
  SharedBook.Api.IntegrationTests/
  SharedBook.ArchitectureTests/
```

## Lancer le projet

Prérequis : SDK .NET 11, charge de travail .NET MAUI, Docker Desktop.

```bash
# Lancer l'API et le tableau de bord Aspire
dotnet run --project src/SharedBook.AppHost

# Lancer les tests
dotnet test --solution SharedBook.Tests.slnf
```

Docker Desktop doit être démarré : Aspire et les tests d'intégration lancent SQL Server dans un conteneur.

La CI (GitHub Actions) lance les mêmes tests à chaque envoi sur `main` et à chaque pull request.

Les tests passent par le filtre `SharedBook.Tests.slnf`, qui ne contient que les projets de tests : lancé sur toute la solution, `dotnet test` essaierait aussi de démarrer l'app mobile sur un appareil.

## La connexion

L'app se connecte avec Google, puis utilise les jetons de l'API (détails dans [architecture.md](docs/architecture.md#connexion)).

- **La clé qui signe les jetons** est générée par Aspire au premier lancement et gardée sur la machine, hors du dépôt : rien à faire.
- **Les identifiants clients Google** (console Google Cloud) se déclarent dans `Authentication:Google:ClientIds`. Ils seront créés avec l'app mobile ; d'ici là, `POST /auth/google` répond que la connexion n'est pas configurée, et les tests remplacent Google par un faux.

## Le catalogue de livres

Les livres viennent de Google Books, avec Open Library en secours (détails dans [architecture.md](docs/architecture.md#le-catalogue-de-livres)).

Open Library fonctionne sans rien configurer. Google Books demande une clé d'API (console Google Cloud, API « Books ») ; sans elle, il n'est pas interrogé. En local, on la range dans les secrets utilisateur de l'API, hors du dépôt :

```bash
dotnet user-secrets set "Catalog:GoogleBooksApiKey" "<votre clé>" --project src/SharedBook.Api
```

Des tests « de contrat » vérifient les adaptateurs face aux vrais services. Ils dépendent du réseau et ne tournent qu'à la demande :

```bash
dotnet test --project tests/SharedBook.Api.IntegrationTests -- --explicit only
```

Pour y inclure Google Books, définir d'abord la variable d'environnement `SHAREDBOOK_GOOGLE_BOOKS_API_KEY`.

## Faire évoluer la base de données

Après une modification du modèle (une entité ou sa configuration), on crée une migration :

```bash
# Une seule fois : installe l'outil dotnet-ef déclaré dans dotnet-tools.json
dotnet tool restore

# Crée la migration (remplacer NomDeLaMigration)
dotnet ef migrations add NomDeLaMigration --project src/SharedBook.Infrastructure --output-dir Persistence/Migrations
```

En développement, l'API applique les migrations en attente à son démarrage.

## Licence

[MIT](LICENSE)
