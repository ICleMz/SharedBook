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
- **Azure Blob Storage** pour les vocaux (l'émulateur Azurite en local)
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
  SharedBook.Mobile.Core/      logique de l'app (view models, client de l'API, session), sans MAUI
  SharedBook.Mobile/           app .NET MAUI : écrans et services propres à chaque plateforme
  SharedBook.AppHost/          Aspire : lancement local
  SharedBook.ServiceDefaults/  Aspire : logs, santé, configuration commune
tests/
  SharedBook.Domain.Tests/
  SharedBook.Application.Tests/
  SharedBook.Api.IntegrationTests/
  SharedBook.Mobile.Core.Tests/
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

Docker Desktop doit être démarré : Aspire et les tests d'intégration lancent SQL Server et l'émulateur de stockage Azurite (les vocaux) dans des conteneurs.

La CI (GitHub Actions) lance les mêmes tests à chaque envoi sur `main` et à chaque pull request.

Les tests passent par le filtre `SharedBook.Tests.slnf`, qui ne contient que les projets de tests : lancé sur toute la solution, `dotnet test` essaierait aussi de démarrer l'app mobile sur un appareil.

## Essayer l'app sur l'émulateur Android

1. Lancer l'API avec Aspire : `dotnet run --project src/SharedBook.AppHost`.
2. Démarrer l'émulateur, depuis le **Gestionnaire d'appareils Android** de Visual Studio ou avec `emulator -avd <nom>`.
3. Déployer l'app : F5 dans Visual Studio (cible Android), ou en ligne de commande :

```bash
dotnet build src/SharedBook.Mobile/SharedBook.Mobile.csproj -t:Run -f net11.0-android
```

Mieux vaut démarrer l'émulateur avant F5 : quand Visual Studio le lance lui-même, il peut le faire sans accélération matérielle (son test d'accélération bute sur les espaces du chemin du SDK Android), et l'émulateur ne démarre pas.

L'émulateur joint l'API de la machine à l'adresse `http://10.0.2.2:5118`. C'est la seule adresse que l'app a le droit d'appeler en http (`Platforms/Android/Resources/xml/network_security_config.xml`).

**La connexion de développement.** Dans les versions Debug de l'app, l'écran de connexion propose aussi des lecteurs de démo, et un champ pour entrer n'importe quel prénom : le même prénom retrouve le même compte. Cette connexion (`POST /auth/dev`) n'existe que dans l'environnement de développement.

**Les données de démo.** Lancée par Aspire, l'API crée une seule fois quatre lecteurs, de quoi vivre tout de suite le moment où l'on découvre les réactions de ses amis :

- **Léa** en est au chapitre 8 des *Misérables* et au chapitre 3 de *Bel-Ami* ; elle a fini *L'Étranger*. Elle est amie avec Manon et Chloé.
- **Manon** et **Chloé** ont lu *Les Misérables* avant elle et ont réagi en chemin. En terminant le chapitre 8, Léa découvre leurs réactions.
- **Hugo** a envoyé une demande d'ami à Léa, qu'elle peut accepter.
- *L'Étranger* a été noté par Léa, Manon et Chloé : trois notes, assez pour afficher sa moyenne (4,0).

Pour repartir de zéro, supprimer les volumes Docker de SQL Server et d'Azurite créés par Aspire : les données de démo sont recréées au lancement suivant.

## Essayer l'app sur son iPhone, sans Mac et sans payer

Un compte Apple gratuit suffit pour installer l'app sur son propre iPhone. Les limites : l'app expire au bout de **7 jours** (il suffit de la réinstaller), « Se connecter avec Apple » n'y marche pas (Google, oui), et trois apps installées ainsi au plus. TestFlight, pour la faire essayer à d'autres, demandera le programme Apple Developer.

**1. Rendre l'API joignable.** Le téléphone ne voit pas le PC : un tunnel [Microsoft Dev Tunnels](https://learn.microsoft.com/azure/developer/dev-tunnels/) lui donne une adresse https publique, tant que le PC est allumé et qu'Aspire tourne.

```bash
# Une seule fois : l'outil, la connexion (compte Microsoft ou GitHub), et un tunnel permanent vers le port de l'API
winget install Microsoft.devtunnel
devtunnel user login
devtunnel create sharedbook --allow-anonymous
devtunnel port create sharedbook -p 5118

# À chaque séance de test, Aspire lancé : affiche l'adresse du tunnel (https://….devtunnels.ms)
devtunnel host sharedbook
```

Le tunnel est ouvert à tous ceux qui en connaissent l'adresse, comme le serait l'API en ligne : on le coupe (Ctrl+C) après les tests. En développement, l'API ouvre aussi la connexion par simple prénom (`POST /auth/dev`), qui ne donne accès qu'aux comptes de démo.

**2. Compiler l'app.** Sur GitHub, onglet **Actions › iPhone › Run workflow**, avec l'adresse du tunnel. Une machine macOS de GitHub compile l'app (une vingtaine de minutes) ; le fichier `SharedBook.ipa` se télécharge en bas de la page de l'exécution (« Artifacts »).

**3. L'installer.** Avec [Sideloadly](https://sideloadly.io/) sur le PC :

1. Installer d'abord iTunes et iCloud **depuis le site d'Apple** (les versions du Microsoft Store ne conviennent pas), puis Sideloadly.
2. Brancher l'iPhone en USB, glisser `SharedBook.ipa` dans Sideloadly, entrer son identifiant Apple et lancer. Sideloadly demande le mot de passe du compte Apple : un compte secondaire, créé pour l'occasion, évite de confier celui de tous les jours.
3. Sur l'iPhone : **Réglages › Confidentialité et sécurité › Mode développeur** (le téléphone redémarre), puis **Réglages › Général › VPN et gestion de l'appareil** pour faire confiance au compte qui a signé l'app.

On se connecte ensuite avec Google. La version iPhone est compilée en Release : la connexion de développement n'y apparaît pas.

## La connexion

L'app se connecte avec Google (Android et iPhone) ou Apple (iPhone), puis utilise les jetons de l'API (détails dans [architecture.md](docs/architecture.md#connexion)). La clé qui signe les jetons de l'API est générée par Aspire au premier lancement et gardée sur la machine, hors du dépôt : rien à faire. Les tests remplacent Google et Apple par des faux : ils n'ont besoin d'aucun réglage.

### Google

Dans la [console Google Cloud](https://console.cloud.google.com/), avec le projet de SharedBook :

1. **Google Auth Platform › Branding** : le nom de l'app (SharedBook) et une adresse de contact. L'app reste « en test » : Google y réserve aux **utilisateurs test** (Audience) les autorisations sensibles. SharedBook ne demande que l'identité et le nom (`openid profile`) : à l'essai, un compte Google absent de la liste a pu se connecter.
2. **Clients › Créer un client**, trois fois :
   - **Application Web** : c'est pour lui que Google émet les jetons sur Android. Aucune adresse de redirection à remplir.
   - **Android** : le nom du package `com.sharedbook.app` et l'empreinte SHA-1 du certificat qui signe l'app. En développement, celui de débogage, à lire avec la commande ci-dessous. Ce client n'apparaît pas dans le code : Google s'en sert pour reconnaître l'app.
   - **iOS** : l'identifiant de l'app `com.sharedbook.app`.
3. Les identifiants des clients **Web** et **iOS** vont dans l'app (`src/SharedBook.Mobile/Services/SignInSettings.cs`) et dans l'API (`Authentication:Google:ClientIds`, dans `appsettings.json`), qui n'accepte que les jetons émis pour eux. Ce ne sont pas des secrets : ils sont dans le dépôt. Le code secret du client Web, lui, ne sert pas : l'app n'échange jamais de code avec ce client.
4. Pour l'iPhone, le schéma de retour est déclaré dans `Platforms/iOS/Info.plist` : l'identifiant du client iOS à l'envers (`com.googleusercontent.apps.<…>`), dans `CFBundleURLTypes`.

C'est fait pour le projet Google Cloud de SharedBook : il n'y a rien à refaire, sauf pour utiliser son propre projet.

L'empreinte SHA-1 du certificat de débogage (le mot de passe `android` est celui, connu de tous, des certificats de débogage) :

```bash
keytool -list -v -keystore "%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore" -alias androiddebugkey -storepass android
```

Sur l'émulateur, il faut un compte Google ajouté dans les réglages du téléphone : c'est lui que propose la fenêtre de connexion.

### Apple

« Se connecter avec Apple » demande le programme Apple Developer et une compilation iOS (voir [Tester sur iPhone sans Mac](docs/architecture.md#tester-sur-iphone-sans-mac)) :

1. Sur [developer.apple.com](https://developer.apple.com/account/resources/identifiers/list), créer l'identifiant de l'app `com.sharedbook.app` et y cocher la capacité **Sign In with Apple**. L'app la déclare déjà (`Platforms/iOS/Entitlements.plist`).
2. L'API accepte déjà les jetons émis pour `com.sharedbook.app` (`Authentication:Apple:ClientIds`, dans `appsettings.json` : ce n'est pas un secret). Si l'identifiant de l'app change, le changer aussi là.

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
