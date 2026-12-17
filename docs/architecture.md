# SharedBook : architecture technique

> Décisions prises en décembre 2026. Ce document décrit le **comment**. Le **quoi** et le **pourquoi** sont dans [vision.md](vision.md).

## Vue d'ensemble

```
              App iPhone (.NET MAUI)
                      │  HTTPS / JSON
                      ▼
        API ASP.NET Core (.NET 11) ───── Google, Apple (vérifient la connexion)
           │                │        └─── Google Books / Open Library
           ▼                ▼
       SQL Server      Azure Blob Storage
    (comptes, livres,    (les vocaux)
     réactions…)
```

Tout est en C#, de l'app au serveur : l'app et l'API partagent les mêmes objets d'échange (projet `SharedBook.Contracts`).

## Choix techniques

| Sujet | Choix | Pourquoi |
|---|---|---|
| Langage et plateforme | C# sur **.NET 11** | Sortie en novembre 2026, maintenue jusqu'au 14 novembre 2028 (les versions STS sont supportées 24 mois depuis 2025). C'est la version installée par Visual Studio 2026. |
| App mobile | **.NET MAUI**, modèle MVVM avec CommunityToolkit.Mvvm | Standard Microsoft pour le mobile en C#, successeur de Xamarin, le plus documenté. |
| Serveur | **API ASP.NET Core**, un seul service (monolithe) | Des microservices n'apporteraient que de la complexité. |
| Organisation du serveur | **Clean Architecture** : Domain, Application, Infrastructure, Api | Les règles métier sont isolées et testables sans base ni HTTP. |
| Base de données | **SQL Server** avec **Entity Framework Core** | Référence des stacks Microsoft, déjà installé. EF Core est imposé. |
| Vocaux | **Azure Blob Storage** (émulateur Azurite en local) | Les fichiers ne vont pas en base. Stockage peu cher, intégré à l'écosystème. |
| Connexion | **Google** et **Apple**, puis jetons propres à l'API | Le reste de l'app ne dépend ni de Google ni d'Apple. Ajouter un compte email reviendrait à ajouter un fournisseur. |
| Catalogue de livres | **Google Books**, **Open Library** en secours | Bonne couverture des livres français. Les deux derrière une interface commune. |
| Développement local | **Aspire** | Lance l'API, SQL Server et l'émulateur de stockage Azurite en une commande, avec un tableau de bord des logs. |
| Tests | **xUnit**, **Testcontainers**, tests d'architecture | Voir la section Tests. |
| Intégration continue | **GitHub Actions** | Compilation et tests à chaque envoi, et compilation de l'app iPhone sur une machine macOS, gratuite pour un dépôt public. |
| Hébergement | **Azure**, quand la V1 sera prête | Voir la section Hébergement. |

**Bibliothèques volontairement écartées :**
- **MediatR** est devenu payant pour les entreprises en 2025. On écrit nos propres petits gestionnaires de cas d'usage : c'est simple et ça montre qu'on comprend le principe.
- **FluentAssertions** est lui aussi devenu payant (version 8). On utilisera les assertions de xUnit, ou Shouldly si besoin.

## Le serveur

### Les couches

```
        Api  ───────────►  Application  ───────────►  Domain
         │                     ▲                        ▲
         └──► Infrastructure ──┴────────────────────────┘
```

- **Domain** : les entités (`User`, `Book`, `Reading`, `Reaction`, `Friendship`) et leurs règles. Aucune dépendance externe : ni EF Core, ni ASP.NET.
- **Application** : les cas d'usage (« terminer un chapitre », « publier une réaction », « ajouter un ami »), rangés par fonctionnalité. Elle définit les interfaces dont elle a besoin (dépôt de données, stockage de fichiers, catalogue de livres) sans les implémenter.
- **Infrastructure** : les implémentations concrètes de ces interfaces (EF Core et SQL Server, Azure Blob Storage, Google, Apple, Google Books, Open Library).
- **Api** : les points d'entrée HTTP. Ils restent minces et ne font qu'appeler la couche Application. C'est aussi là qu'on assemble le tout (injection de dépendances).

**La règle d'or :** les dépendances pointent vers Domain, jamais l'inverse. Des tests d'architecture le vérifient automatiquement.

### Les principes du Domain

- **Des identifiants typés** (`UserId`, `BookId`…) plutôt que des `Guid` : le compilateur refuse de confondre un livre et un utilisateur. Ce sont des Guid version 7, triés par date, ce qui convient bien aux index SQL.
- **Des objets valeur** pour les données qui ont des règles : un `Isbn` est toujours valide et normalisé en ISBN-13, un contenu de réaction respecte toujours ses limites.
- **Des entités qui protègent leurs règles** : on ne modifie pas une propriété directement, on appelle une méthode (`FinishChapter`, `Accept`…) qui vérifie la règle et lève une `DomainException` si elle n'est pas respectée.
- **Pas d'horloge dans le Domain** : la date courante est passée en paramètre, pour que les tests soient reproductibles.

### La couche Application

- **Un cas d'usage = une commande + un gestionnaire.** `StartReadingCommand` décrit la demande, `StartReadingHandler` l'exécute : il charge les objets, appelle le Domain (qui applique les règles), puis enregistre. Pas de MediatR : l'API appellera directement le gestionnaire.
- **Des dépôts** (*repositories*) : des interfaces déclarées dans Application (`IReadingRepository`…), implémentées avec EF Core dans Infrastructure. Ils ne proposent que ce dont les cas d'usage ont besoin.
- **Une unité de travail** (`IUnitOfWork`) : les dépôts préparent les changements, un seul `SaveChangesAsync` les enregistre ensemble. C'est le DbContext qui joue ce rôle.
- **L'horloge** est un `TimeProvider`, fourni par .NET et injecté dans les gestionnaires : les tests le remplacent par une horloge arrêtée.
- **L'utilisateur courant** est passé dans la commande (`ReaderId`, `AuthorId`). C'est l'API qui le lira dans le jeton de connexion.
- **Les erreurs** sont des exceptions typées, que l'API traduit en réponses HTTP : `NotFoundException` (un livre ou une lecture introuvable, 404), `ConflictException` (un livre déjà commencé, 409), `DomainException` (une règle métier enfreinte, 400), `AuthenticationFailedException` (une connexion refusée, 401).

| Cas d'usage | Gestionnaire |
|---|---|
| Se connecter avec Google ou Apple | `SignInHandler` (crée le compte à la première connexion) |
| Prolonger la session | `RefreshSessionHandler` |
| Se déconnecter | `SignOutHandler` |
| Voir son profil | `GetCurrentUserHandler` |
| Demander quelqu'un en ami (par son code) | `SendFriendRequestHandler` |
| Accepter une demande d'ami | `AcceptFriendRequestHandler` |
| Refuser, annuler ou retirer un ami | `RemoveFriendHandler` |
| Voir ses amis et ses demandes | `GetFriendsHandler` |
| Commencer un livre | `StartReadingHandler` |
| Terminer un chapitre | `FinishChapterHandler` |
| Terminer le livre | `FinishBookHandler` |
| Publier une réaction | `PostReactionHandler` (sans visibilité précisée, celle choisie par défaut par l'auteur) |
| Voir les réactions d'un chapitre | `GetChapterReactionsHandler` |
| Voir où j'en suis dans un livre | `GetReadingHandler` |
| Chercher un livre dans les catalogues | `SearchCatalogHandler` |
| Ajouter un livre par l'ISBN d'une édition (qui rejoint son œuvre si elle est déjà là) | `AddBookHandler` |
| Voir la fiche d'un livre | `GetBookHandler` |

### Les routes de l'API

Toutes exigent un utilisateur connecté, sauf la connexion et les contrôles de santé. L'utilisateur est celui du jeton : aucune route ne prend d'identifiant d'utilisateur, on ne peut donc pas agir au nom de quelqu'un d'autre.

| Route | Rôle |
|---|---|
| `POST /auth/google`, `POST /auth/apple`, `POST /auth/refresh`, `POST /auth/sign-out` | Connexion (voir plus bas). Apple reçoit aussi le nom, à la première connexion : `{ "idToken": "…", "displayName": "Léa Martin" }` |
| `POST /auth/dev` | Développement seulement : se connecter avec un simple prénom, `{ "displayName": "Léa" }`. La route n'existe pas ailleurs |
| `GET /me` | Mon profil, avec mon code ami et le mode de lecture de mes prochains livres |
| `PUT /me/reading-mode` | Le mode de lecture de mes prochains livres : `{ "mode": "landmarks" }` (`surprise`, `landmarks` ou `everything`) |
| `GET /readings` | Mes lectures : celles en cours d'abord, avec les amis qui lisent le même livre |
| `GET /friends` | Mes amis, les demandes reçues et envoyées |
| `POST /friends/requests` | Demander quelqu'un en ami avec son code : `{ "friendCode": "K7QM-4XPA" }` (201, ou 200 s'il avait déjà demandé : vous êtes amis) |
| `POST /friends/requests/{userId}/accept` | Accepter la demande de cette personne |
| `DELETE /friends/{userId}` | Refuser sa demande, annuler la mienne, ou retirer cet ami |
| `GET /books/search?q=…` | Chercher un livre dans les catalogues publics |
| `POST /books` | Ajouter un livre par l'ISBN d'une de ses éditions : `{ "isbn": "978-2-07-036002-4" }` (201, ou 200 si l'œuvre était déjà là, dans cette édition ou une autre) |
| `GET /books/{bookId}` | La fiche d'un livre |
| `POST /books/{bookId}/reading` | Commencer un livre (201) ; avec `{ "alreadyRead": true }`, l'ajouter comme déjà lu : il est terminé tout de suite, et peut être noté |
| `PUT /books/{bookId}/reading/rating` | Noter un livre terminé, ou changer sa note : `{ "stars": 4 }` (de 1 à 5 ; 400 si le livre n'est pas terminé) |
| `GET /books/{bookId}/ratings` | Les notes du livre : la moyenne publique et anonyme (absente sous 3 notes), ma note, et celles de mes amis |
| `GET /books/{bookId}/reading` | Où j'en suis dans ce livre |
| `POST /books/{bookId}/reading/finished-chapters` | Terminer un chapitre : `{ "chapter": 4 }` |
| `POST /books/{bookId}/reading/finish` | Terminer le livre |
| `PUT /books/{bookId}/reading/mode` | Changer le mode de lecture de ce livre : `{ "mode": "everything" }` |
| `GET /books/{bookId}/reading/upcoming-reactions` | Les réactions de mes amis placées plus loin que moi, selon mon mode : rien, des repères sans contenu, ou tout |
| `POST /books/{bookId}/chapters/{chapter}/reactions` | Publier une réaction (201) |
| `GET /books/{bookId}/chapters/{chapter}/reactions` | Les réactions que je peux voir, de la plus ancienne à la plus récente |
| `GET /books/{bookId}/reactions?fromChapter=2&toChapter=15` | Les réactions que je peux voir sur plusieurs chapitres, dans l'ordre du livre : tout ce qu'une longue session a débloqué |
| `PUT /books/{bookId}/chapters/{chapter}/voice-reactions/{reactionId}?visibility=friends` | Publier un vocal : le corps est le fichier audio (`audio/mp4`). L'identifiant est choisi par l'app (201, ou 200 si ce vocal est déjà arrivé) |
| `GET /reactions/{reactionId}/voice` | Le fichier audio d'un vocal, si je peux voir son contenu (404 sinon) |
| `PUT /reactions/{reactionId}/listened` | J'ai écouté ce vocal : sa pastille « nouveau » disparaît (204) |

- **Les objets d'échange** vivent dans `SharedBook.Contracts`, partagé avec l'app. Ils ne dépendent ni du Domain ni de l'Application (un test d'architecture le vérifie) : l'app installée sur les téléphones ne casse pas quand le Domain évolue.
- **Le JSON est lisible** : les énumérations s'écrivent en mots (`"friends"`, `"love"`), et le contenu d'une réaction porte son type : `{ "type": "emotion", "emotion": "love" }`, `{ "type": "text", "text": "…" }` ou `{ "type": "voice", "durationMs": 42000 }`. Un vocal d'ami pas encore écouté porte `"isUnheard": true`.
- **Les endpoints restent minces** : ils traduisent la requête en commande, appellent le gestionnaire, puis traduisent le résultat. Aucune règle métier dans l'API.

### Le catalogue de livres

| Sujet | Choix |
|---|---|
| Sources | **Google Books** d'abord (meilleure couverture des livres français, des résumés), **Open Library** en secours (libre, sans clé, mais peu de résumés). Chaque source est un adaptateur derrière l'interface `IBookCatalog` ; en ajouter une, c'est ajouter une classe. |
| Clé Google Books | Sans clé d'API, Google partage un petit quota entre tous les inconnus, presque toujours épuisé (nos essais ont reçu des erreurs 429). Sans clé configurée, Google Books n'est donc pas interrogé, et Open Library répond seul. |
| Secours | Les catalogues sont interrogés dans l'ordre ; le premier qui trouve quelque chose l'emporte. Une panne (réseau, quota, délai de 10 secondes dépassé) fait passer au suivant. Si aucun ne répond : erreur 503, « réessayez plus tard ». |
| Un livre = une œuvre | Un livre de SharedBook est une **œuvre**, avec ses **éditions** (une par ISBN). Ce qui relie les éditions, c'est l'identifiant d'œuvre d'**Open Library** (« OL93842W » pour *Bel-Ami*) : ses résultats de recherche sont déjà des œuvres, et chaque édition y indique son œuvre. Google Books ne connaît pas les œuvres : quand il décrit une édition, on demande son œuvre à Open Library. Les données d'Open Library ne sont pas parfaites (une même œuvre y existe parfois deux fois) : le regroupement est bon, pas infaillible. |
| Ajout d'un livre | Par l'**ISBN** d'une édition seulement : l'API va chercher elle-même le titre, les auteurs et le résumé dans le catalogue. Personne ne peut glisser un faux titre dans SharedBook, que tous les lecteurs partagent. Une édition déjà présente renvoie son livre ; une nouvelle édition d'une œuvre déjà présente **rejoint ce livre** (200) ; sinon, le livre est créé (201). Dans tous les cas, les lecteurs d'une même œuvre se retrouvent sur les mêmes réactions. Si aucun catalogue ne connaît l'œuvre, le livre est créé seul : il ne sera pas regroupé, mais reste lisible. |
| Recherche | Les résultats sans ISBN sont écartés (on ne pourrait pas les ajouter), et une œuvre n'apparaît qu'une fois. Celles déjà dans SharedBook, dans n'importe quelle édition, sont signalées avec l'identifiant de leur livre. |
| Édition montrée | L'app est en français : Open Library reçoit `lang=fr` et joint à chaque œuvre l'édition qui répond le mieux à la recherche, en français si possible. On montre son titre, son ISBN et sa couverture, qui vont ensemble : ajouter le livre donne bien ce titre-là. Si elle n'a pas d'ISBN, on se rabat sur l'œuvre et l'un de ses ISBN, en préférant ceux des éditions de langue française (préfixe 978-2 ou 979-10). Sans cela, on voyait le titre original de l'œuvre (« Throne of Glass » pour *Keleana*) et le premier ISBN venu, parfois celui d'une traduction chinoise. |

### La règle de visibilité

C'est le cœur métier, elle vit dans Domain (`Reaction.DisclosureTo`) :

> Je vois ce que dit une réaction si son auteur m'y a donné accès **ET** si j'ai terminé le chapitre où elle est placée, ou si j'ai choisi de tout voir pour ce livre.

Plus précisément, l'auteur voit toujours ses réactions. Pour les autres lecteurs, une réaction est :
- **cachée** sans accès : il faut que sa visibilité soit « Mes amis », être ami de l'auteur et avoir commencé le livre ;
- **visible** si son chapitre est **inférieur ou égal** au dernier chapitre terminé (ou si le livre est terminé) ;
- sinon, selon le mode de lecture du livre : cachée (Surprise), **un repère** (Repères : l'auteur, le chapitre, et s'il s'agit d'un vocal, jamais le contenu), ou visible (Tout voir).

Le filtre est fait par l'API : en mode Repères, le contenu d'une réaction à venir n'est jamais envoyé au téléphone. Un test d'intégration le vérifie sur le JSON brut.

La règle est testée unitairement dans Domain, et n'est écrite qu'à cet endroit. Pour afficher les réactions d'un chapitre, la base fait un premier tri (ce livre, ce chapitre, mes amis et moi), ce qui évite de tout charger ; la règle du Domain tranche ensuite, réaction par réaction. La traduire en SQL l'aurait dupliquée, avec le risque de voir les deux versions diverger.

## La base de données

SQL Server, avec Entity Framework Core. Tout le mapping vit dans `SharedBook.Infrastructure/Persistence` : le Domain ne sait pas qu'une base existe.

| Sujet | Choix |
|---|---|
| Identifiants typés | Stockés en `uniqueidentifier`, grâce à des convertisseurs déclarés une fois pour toutes (conventions du DbContext) |
| Énumérations | Stockées en texte (`Friends` plutôt que `1`) : la base reste lisible, et réordonner les valeurs dans le code ne corrompt rien |
| Éditions | Une table `BookEditions`, une ligne par ISBN (`varchar(13)`, clé primaire) : une édition n'appartient qu'à un livre. Pour EF Core, les éditions font partie du livre (`OwnsMany`) : elles sont chargées et enregistrées avec lui |
| Œuvre | `WorkKey`, `varchar(20)`, unique parmi les livres dont l'œuvre est connue |
| Note | Une colonne `Rating` de la lecture (de 1 à 5, vide sans note). Dans le Domain, c'est un objet valeur ; EF Core le range comme un *type complexe* plutôt qu'avec un convertisseur, pour que la base sache calculer les moyennes elle-même (un `GROUP BY` ne renvoie que le nombre de notes et leur somme). La règle d'affichage (à partir de 3 notes, une décimale) reste dans le Domain |
| Auteurs d'un livre | Une colonne JSON (`["Albert Camus"]`), gérée nativement par EF Core |
| Contenu d'une réaction | Une colonne JSON (`{"type":"emotion","emotion":"Shock"}`). EF Core ne sait pas répartir une hiérarchie d'objets valeur sur plusieurs colonnes ; le JSON garde le Domain intact, et SQL Server sait le lire si besoin (pour compter les émotions, par exemple) |
| Relations | Des clés étrangères sans propriété de navigation (le Domain ne référence que des identifiants), en `Restrict` : rien n'est supprimé en cascade |
| Contraintes | Une lecture par utilisateur et par livre, une seule demande d'ami de A vers B, pas d'amitié avec soi-même, un code ami unique par utilisateur |
| Code ami | `char(9)` (« K7QM-4XPA »). 8 caractères tirés par un générateur cryptographique, dans un alphabet sans caractères ambigus (ni 0/O, ni 1/I/L) : plus de 800 milliards de codes possibles |

**Les migrations** décrivent l'évolution du schéma, étape par étape. Elles sont générées par l'outil `dotnet ef`, installé localement au dépôt (`dotnet-tools.json`) pour que tout le monde ait la même version. En développement, l'API applique les migrations en attente au démarrage. En production, on les appliquera au moment du déploiement.

**En local**, Aspire lance SQL Server dans un conteneur Docker, avec un volume pour garder les données entre deux lancements, et transmet la chaîne de connexion à l'API.

**Les données de démo.** En développement, quand `DemoData:Enabled` vaut vrai (Aspire l'active), l'API crée au démarrage quatre lecteurs, trois livres, des amitiés et des réactions : de quoi essayer l'app sans rien saisir. Elles ne sont créées qu'une fois : si un compte de développement existe déjà, l'API n'y touche pas. Un test d'intégration vérifie le scénario de démo de bout en bout (ce que Léa voit au chapitre 7, puis au chapitre 8).

## L'app mobile

Deux projets, pour que la logique de l'app se teste sans téléphone :

| Projet | Contenu |
|---|---|
| `SharedBook.Mobile.Core` | Les view models (MVVM avec CommunityToolkit.Mvvm), le client de l'API, la session et les interfaces de navigation. C'est une simple bibliothèque .NET, sans MAUI : ses tests tournent partout, CI comprise. Un test d'architecture vérifie qu'elle ne dépend ni de MAUI, ni du Domain, ni de l'Application. |
| `SharedBook.Mobile` | L'app MAUI : les écrans XAML, les contrôles dessinés (icônes d'émotion, couvertures), et ce qui dépend de la plateforme (stockage sécurisé, partage, navigation Shell). |

| Sujet | Choix |
|---|---|
| Écrans | XAML avec liaisons compilées (`x:DataType`) : une faute dans une liaison casse la compilation au lieu d'échouer en silence. |
| Couleurs et mode sombre | Deux palettes aux mêmes clés, `LightColors` et `DarkColors`. Les écrans n'écrivent jamais une couleur en dur, et lisent les leurs en `DynamicResource` : le `ThemeService` n'a qu'à remplacer la palette pour tout redessiner, sans redémarrer. Le lecteur choisit dans son profil : automatique (comme le téléphone), clair ou sombre ; le choix est gardé sur le téléphone, et transmis au système (`UserAppTheme`) pour ce que l'app ne dessine pas elle-même, comme les boîtes de dialogue. Une clé distingue le vert encre du texte (`Ink`, qui devient clair en mode sombre) de celui des panneaux (`InkBackground`, qui reste vert : connexion, révélation, prochain arrêt, code ami). |
| Navigation | Les view models passent par une interface, `INavigator` : ils disent où aller, Shell s'occupe du reste. Les tests utilisent un faux navigateur. |
| Client de l'API | Écrit à la main sur `HttpClient`, avec les objets de `SharedBook.Contracts`. Une erreur de l'API (Problem Details) devient une `ApiException`, dont le message en français s'affiche tel quel. |
| Session | Les jetons sont gardés dans le stockage sécurisé du téléphone (`SecureStorage`). Un gestionnaire HTTP joint le jeton d'accès à chaque requête. Le jeton est renouvelé une minute avant son expiration, et jamais deux fois en même temps : l'API fermerait la session si le même jeton de rafraîchissement servait deux fois. Si l'API refuse la session, l'app revient à l'écran de connexion. |
| http en développement | L'app parle à l'API locale en http (`10.0.2.2` depuis l'émulateur Android) ; c'est la seule adresse autorisée en clair. L'API ne redirige pas http vers https : une app mobile ne suit pas toujours les redirections, et son jeton aurait déjà voyagé en clair. En production, c'est l'hébergement qui imposera https. |

| Vocaux | Plugin.Maui.Audio enregistre (AAC) et lit les vocaux, derrière deux interfaces de `SharedBook.Mobile.Core` (`IVoiceRecorder`, `IAudioOutput`) : les view models se testent avec de faux micros. Un seul vocal joue à la fois. Les vocaux écoutés sont gardés dans le cache de l'app. Le micro demande une autorisation au premier enregistrement. Android 12 au minimum : l'enregistrement en AAC du plugin l'exige. Voir « Publier et écouter un vocal » pour la file d'attente hors ligne. |

À venir :
- **Vocaux, app fermée** : envoyer la file d'attente même quand l'app est fermée (voir plus bas).
- **Scan du code-barres** pour ajouter un livre par son ISBN.

## Les flux principaux

### Connexion

1. L'app demande à Google ou à Apple de connecter l'utilisateur, et reçoit un jeton d'identité.
2. Elle l'envoie à l'API (`POST /auth/google` ou `POST /auth/apple`), qui le vérifie : signé par le fournisseur, émis pour SharedBook, pas expiré.
3. L'API crée ou retrouve le compte, ouvre une **session** pour l'appareil, puis délivre **ses propres jetons** : un jeton d'accès de 15 minutes et un jeton de rafraîchissement.
4. Quand le jeton d'accès expire, l'app en demande un nouveau (`POST /auth/refresh`) sans repasser par le fournisseur.

| Sujet | Choix |
|---|---|
| Vérification du jeton | Norme OpenID Connect, suivie par Google comme par Apple : l'API lit les clés publiques du fournisseur (et les relit quand il en change), puis vérifie la signature, l'émetteur, l'application destinataire et la date d'expiration. Un seul vérificateur, `OpenIdConnectIdTokenValidator`, réglé une fois pour chaque fournisseur. |
| Lien avec le fournisseur | Par l'identifiant de la personne chez lui (`sub`), qui ne change jamais, contrairement à l'email. SharedBook ne garde ni l'email ni la photo : seulement le nom affiché. |
| Le nom avec Apple | Apple ne met jamais le nom dans son jeton, et ne le donne à l'app qu'à la toute première connexion. L'app le transmet alors à côté du jeton ; l'API ne s'en sert qu'à la création du compte. Sans nom (la personne l'a caché), le compte s'appelle « Lecteur », modifiable ensuite. |
| Applications destinataires | L'API n'accepte que les jetons émis pour les identifiants clients de SharedBook, déclarés dans `Authentication:Google:ClientIds` (le client « Web » utilisé par Android, et le client iOS) et `Authentication:Apple:ClientIds` (l'identifiant de l'app iPhone, `com.sharedbook.app`). Un jeton Google présenté à `/auth/apple` est refusé : chaque route n'écoute que son fournisseur. |
| Jeton d'accès | Un JWT signé par l'API (HMAC-SHA256), qui ne contient que l'identifiant de l'utilisateur. Il n'est pas stocké : l'API vérifie sa signature à chaque requête. |
| Jeton de rafraîchissement | 32 octets aléatoires. La base n'en garde que l'empreinte SHA-256 : une fuite de la base ne permet pas d'ouvrir les sessions. |
| Rotation | Chaque rafraîchissement remplace le jeton. Si un ancien jeton revient, il a sans doute été copié : la session est fermée par précaution. L'app ne doit donc jamais lancer deux rafraîchissements en même temps. |
| Durée d'une session | 60 jours, prolongés à chaque utilisation. Une session par appareil ; la déconnexion (`POST /auth/sign-out`) ne ferme que celle de l'appareil. |
| Protection des routes | Sécurisée par défaut : toute route exige un jeton, sauf celles marquées explicitement comme ouvertes (connexion, contrôles de santé). |
| Clé de signature | Jamais dans le dépôt. En local, Aspire la génère au premier lancement et la garde sur la machine. En production, elle viendra d'Azure Key Vault. |
| Erreurs | Au format « Problem Details » (RFC 9457), avec un message en français que l'app peut afficher : 400 règle non respectée, 401 connexion refusée, 404 introuvable, 409 conflit. |

**Pourquoi pas ASP.NET Core Identity ?** Il apporte son propre modèle d'utilisateur, ses tables et ses écrans de connexion par mot de passe. Ici, le compte est un `User` du Domain, on ne se connecte qu'avec Google ou Apple, et l'API n'a besoin que d'émettre et de vérifier ses jetons. Le faire nous-mêmes reste court, et chaque règle est visible et testée.

Apple exige « Se connecter avec Apple » pour publier sur l'App Store dès qu'une app propose la connexion Google : c'est pourquoi les deux arrivent ensemble. Un compte peut être relié à plusieurs fournisseurs, mais l'app ne propose pas encore de relier un compte Google et un compte Apple : se connecter avec l'un puis l'autre crée deux comptes.

**Dans l'app**, chaque téléphone a sa façon de faire, derrière une seule interface (`IExternalSignIn`) :

| Plateforme | Google | Apple |
|---|---|---|
| Android | Le gestionnaire d'identifiants du téléphone (Credential Manager) : il affiche les comptes Google du téléphone et remet directement un jeton émis pour le client « Web » de SharedBook | Pas proposé |
| iPhone | La page de Google, dans une fenêtre sécurisée du système (`WebAuthenticator`). OAuth 2.0 avec PKCE : pas de secret dans l'app, l'app échange elle-même le code contre le jeton | La feuille native « Se connecter avec Apple » (`AppleSignInAuthenticator`), qui demande le nom mais pas l'email |
| Windows | Pas proposé : la version Windows ne sert qu'à tester, avec la connexion de développement | Pas proposé |

Tant que les identifiants clients Google ne sont pas déclarés dans l'app (`SignInSettings`), le bouton Google reste désactivé. La connexion de développement n'apparaît que dans les versions Debug de l'app.

### Publier et écouter un vocal

1. Le lecteur enregistre son vocal, le réécoute s'il veut, puis le publie.
2. L'app lui donne un **identifiant** et le range dans sa **file d'attente**, sur le téléphone : à partir de là, il ne peut plus être perdu.
3. Elle l'envoie à l'API (`PUT /books/{bookId}/chapters/{chapter}/voice-reactions/{reactionId}`), le fichier audio dans le corps de la requête.
4. L'API **lit la durée dans le fichier** plutôt que de croire l'app, ce qui vérifie au passage qu'il s'agit bien d'un enregistrement audio. Elle range le fichier dans Azure Blob Storage, puis crée la réaction.
5. Pour l'écouter, un ami le télécharge (`GET /reactions/{reactionId}/voice`) : l'API applique la règle de visibilité avant de lire le fichier. L'app le garde ensuite en cache, puis signale l'écoute (`PUT /reactions/{reactionId}/listened`).

| Sujet | Choix |
|---|---|
| Format | AAC dans un fichier MP4 (`.m4a`), mono, 64 kbit/s : environ 0,5 Mo par minute. **3 minutes maximum** ; le téléphone s'arrête une seconde avant, pour qu'un encodage un peu plus long ne fasse pas refuser le vocal. L'API refuse un fichier de plus de 5 Mo. |
| Le fichier passe par l'API | Plutôt qu'une adresse d'envoi temporaire vers le stockage, qui épargnerait ce travail à l'API. En local, le téléphone ne joint le PC que par le tunnel, qui ne mène qu'à l'API, pas à l'émulateur de stockage. Et un vocal pèse peu. On y gagne une règle de visibilité appliquée à chaque écoute, et une seule porte d'entrée, avec la même authentification. |
| Envoi rejoué | Le réseau peut couper après que l'API a reçu le vocal, mais avant que l'app ait sa réponse : l'app renverra le même vocal. Comme son identifiant vient de l'app, l'API le reconnaît et répond 200 sans créer de doublon (d'où un `PUT`, idempotent). Un identifiant déjà pris par une autre réaction donne 409. |
| Durée | Lue dans l'en-tête du fichier MP4 (la boîte `mvhd`), sans bibliothèque : quelques dizaines de lignes, testées sur des fichiers fabriqués par les tests. Un fichier sans piste audio est refusé (400). |
| Ordre des opérations | Le fichier d'abord, la réaction ensuite : une réaction ne peut pas exister sans son fichier. Si l'enregistrement de la réaction échoue, le fichier est supprimé. |
| Stockage | Un conteneur `voices` dans Azure Blob Storage, un fichier par réaction (`{reactionId}.m4a`). En local, Aspire lance l'émulateur Azurite ; les tests d'intégration en démarrent un dans Docker, comme SQL Server. |
| Pastille « nouveau » | La table `VoiceListens` retient qui a écouté quel vocal. Les réactions renvoyées par l'API portent `isUnheard` : un vocal d'ami que je n'ai pas encore écouté. L'auteur n'a aucun moyen de savoir qui l'a écouté. |

**La file d'attente du téléphone.** Un dossier de l'app, avec pour chaque vocal en attente son fichier audio et une petite fiche JSON (livre, chapitre, visibilité, auteur, date). La fiche est écrite dans un fichier temporaire puis renommée : une app coupée en pleine écriture ne laisse jamais de fiche à moitié écrite. Une base SQLite aurait apporté une bibliothèque native pour une liste de trois éléments.

- **Quand part-elle ?** Juste après la publication, au démarrage de l'app, quand on y revient, et quand le réseau revient pendant qu'elle est ouverte. Les vocaux partent dans l'ordre où ils ont été enregistrés, un envoi à la fois.
- **Avant de terminer un chapitre**, l'app envoie d'abord les vocaux en attente de ce livre. Sinon, un vocal placé au chapitre 5 arriverait quand le lecteur en est au 7, et l'API le refuserait.
- **Chaque vocal garde son auteur** : si quelqu'un d'autre se connecte sur le téléphone, les vocaux du premier attendent son retour au lieu de partir sous le mauvais nom.
- **Un vocal refusé** par l'API (400, 404 ou 409 : cela ne devrait pas arriver) n'est pas renvoyé en boucle. Il reste sur le téléphone, avec la raison du refus, que l'écran du livre affiche.
- **Plus tard** : l'envoi quand l'app est fermée. Android sait relancer une tâche au retour du réseau (WorkManager). L'iPhone n'offre que l'envoi en arrière-plan du système, et le jeton d'accès, valable 15 minutes, aura souvent expiré quand le réseau reviendra.

### Terminer un chapitre

1. L'app signale à l'API que le chapitre N est terminé (`POST /books/{bookId}/reading/finished-chapters`). Après une longue session, N peut être plusieurs chapitres plus loin.
2. L'API met à jour la position de la lecture.
3. L'app récupère les réactions débloquées, du premier chapitre lu pendant la session jusqu'au chapitre N (`GET /books/{bookId}/reactions?fromChapter=…&toChapter=N`) : c'est le moment magique.

## Tests

| Niveau | Ce qu'on teste | Outils |
|---|---|---|
| Unitaires | Les règles de Domain (visibilité, progression de lecture…) et les cas d'usage d'Application. Pour ces derniers, des *fakes* (dépôts en mémoire, horloge arrêtée) remplacent la base : on vérifie l'état final plutôt que la suite des appels | xUnit |
| Intégration | L'enregistrement en base de chaque entité et les contraintes, les cas d'usage branchés sur les vrais dépôts et le vrai conteneur d'injection, puis l'API de bout en bout (vraies requêtes HTTP, API démarrée en mémoire), avec une vraie base SQL Server lancée dans Docker. Seuls Google et Apple sont remplacés par des faux ; la vérification des jetons est testée à part, avec des jetons signés par nos propres clés RSA | xUnit, Testcontainers, WebApplicationFactory |
| Contrat | Les adaptateurs des catalogues face aux **vrais** Google Books et Open Library, pour vérifier qu'ils comprennent toujours leurs réponses. Ils dépendent du réseau : ils ne tournent qu'à la demande, jamais dans la CI | xUnit (tests `Explicit`) |
| App mobile | Les view models et la session de `SharedBook.Mobile.Core` : validation d'une réaction, renouvellement des jetons (un seul à la fois, même sous appels simultanés), retour à la connexion si la session est refusée, connexion Google et Apple (fenêtre fermée, erreur du fournisseur, nom transmis à Apple), PKCE vérifié sur l'exemple de la RFC 7636. Des fakes remplacent l'API, l'horloge, la navigation et les fournisseurs | xUnit |
| Architecture | Le respect des dépendances entre couches, en lisant les références de chaque assembly, et la concordance entre les énumérations du Domain et celles des Contracts | xUnit, réflexion |

## Tester sur iPhone sans Mac

Apple impose ses outils (Xcode, sur macOS) pour compiler une app iPhone, même en C#. Sans Mac :

- **Hot Restart** (déployer depuis Windows sur un iPhone branché en USB) **n'est plus pris en charge dans Visual Studio 2026**. Il reste dans Visual Studio 2022, qui ne gère pas les versions récentes de .NET. Ce n'est donc pas une option pour nous.
- **La solution retenue :**
  1. Au quotidien, on développe et on teste sur **l'émulateur Android** et en **app Windows**, grâce au côté multiplateforme de MAUI.
  2. La CI compile l'app iOS sur une **machine macOS de GitHub Actions** (workflow `iphone.yml`, gratuit pour un dépôt public) à chaque envoi sur main, pour détecter tôt les problèmes propres à iOS. Le workflow lit la version de Xcode qu'exige le SDK iOS de .NET, et la choisit parmi celles de la machine.
  3. Pour essayer l'app sur son propre iPhone, ce même workflow, lancé à la main, produit un fichier `.ipa` **non signé**. Sideloadly, sur le PC, le signe avec un compte Apple gratuit et l'installe par USB (l'app expire au bout de 7 jours). L'API du PC est jointe par un tunnel (Microsoft Dev Tunnels), dont l'adresse est donnée à la compilation (`-p:SharedBookApiUrl=…`). Pas à pas dans le README.
  4. Quand la V1 est prête, la CI envoie l'app sur **TestFlight**, et on l'installe sur les iPhone des testeurs.
- **Le programme Apple Developer (99 € par an) devient obligatoire à l'étape 4**, pas avant. TestFlight, la publication et « Se connecter avec Apple » en dépendent.

Alternative si besoin : louer un Mac dans le cloud ou emprunter un Mac, et le relier à Visual Studio (« Pair to Mac »).

## Hébergement (plus tard)

Azure est cohérent avec la stack, et ses offres gratuites couvrent largement une app de cette taille :

| Service | Usage | Coût attendu |
|---|---|---|
| Azure Container Apps | L'API | Gratuit en dessous de 180 000 vCPU-secondes, 360 000 Gio-secondes et 2 millions de requêtes par mois |
| Azure SQL Database (offre gratuite) | La base | Gratuit dans la limite d'un quota mensuel, renouvelé chaque mois, sans limite de durée |
| Azure Blob Storage | Les vocaux | Quelques centimes par mois |

Précautions :
- régler la base gratuite pour qu'elle **se mette en pause** une fois le quota atteint, plutôt que de facturer ;
- mettre une **alerte de budget** (par exemple à 5 €) sur l'abonnement ;
- garder Azure derrière les interfaces d'Application : on peut changer d'hébergeur sans toucher au métier.

Aspire sait déployer l'ensemble sur Azure Container Apps.

## Environnement de développement

| Élément | État |
|---|---|
| SDK .NET 11 | Installé (11.0.101) |
| Visual Studio 2026 Community | Installé : c'est lui qu'on utilise, car il gère .NET 11 |
| Charge de travail .NET MAUI | Installée (Android, iOS, Windows) |
| SDK Android | Installé (Android 36 et 37). Émulateur `SharedBook_Pixel_9` (Pixel 9, Android 36, Google Play), à démarrer avant de lancer l'app depuis Visual Studio |
| Docker Desktop | Installé (29.10), nécessaire pour Aspire et Testcontainers |
| SQL Server local | Installé. Pour le dépôt et les tests, SQL Server tourne dans Docker, afin que n'importe qui puisse cloner et lancer le projet. L'instance locale reste utilisable. |

## Structure du dépôt

```
SharedBook/
├── docs/
├── src/
│   ├── SharedBook.Domain/
│   ├── SharedBook.Application/
│   ├── SharedBook.Infrastructure/
│   ├── SharedBook.Api/
│   ├── SharedBook.Contracts/        objets partagés entre l'API et l'app
│   ├── SharedBook.Mobile.Core/      logique de l'app, sans MAUI
│   ├── SharedBook.Mobile/           l'app .NET MAUI
│   ├── SharedBook.AppHost/          Aspire : lancement local
│   └── SharedBook.ServiceDefaults/  Aspire : logs, santé, configuration commune
└── tests/
    ├── SharedBook.Domain.Tests/
    ├── SharedBook.Application.Tests/
    ├── SharedBook.Api.IntegrationTests/
    ├── SharedBook.Mobile.Core.Tests/
    └── SharedBook.ArchitectureTests/
```

Le code est écrit en anglais.

## À décider plus tard

- La **langue des réactions** (idée pour trier les réactions publiques) : pas de colonne prévue maintenant. Avec EF Core, l'ajouter plus tard est une simple migration.
- La découpe de ce document en fiches de décision (ADR), une par choix important, pour le README GitHub.
- Le ménage des sessions expirées (une tâche régulière qui les supprime) et une limite du nombre de tentatives de connexion (*rate limiting*). La même limite protégera les demandes d'ami, pour qu'on ne puisse pas essayer des codes au hasard.
- Changer son code ami s'il a trop circulé.
