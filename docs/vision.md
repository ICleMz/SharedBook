# SharedBook : vision produit

> Nom provisoire. Document de travail issu du brainstorm de décembre 2026.
> Il décrit le **quoi** et le **pourquoi**. Les choix techniques sont dans [architecture.md](architecture.md).

## L'idée en une phrase

Chacun lit un livre à son rythme et laisse des réactions (emoji, texte, vocal) à un endroit précis du livre. Quand un ami arrive au même passage, il découvre ce que les autres ont ressenti à ce moment-là, même s'ils l'ont lu des semaines ou des années plus tôt.

C'est un peu les commentaires horodatés de SoundCloud, appliqués à un livre : l'axe du temps n'est pas l'horloge, c'est la progression dans l'histoire.

## Le problème

L'idée vient de deux grandes lectrices de notre entourage. Aujourd'hui, les lectures communes se font sur WhatsApp, Instagram ou Discord, et coincent toujours au même endroit : personne ne lit à la même vitesse.

- Celui qui lit vite tombe seul sur la révélation et n'a personne à qui en parler sur le moment.
- Celui qui lit lentement doit couper les notifications pour ne pas se faire spoiler.
- Quand le second arrive enfin au passage, l'émotion du premier est retombée : on en parle à froid.

SharedBook capte l'émotion **sur le moment** et la **rejoue au bon endroit** pour les autres.

## Le moment magique

> Tu finis le chapitre de la révélation, tu ouvres l'app, et tu tombes sur le vocal de ton amie qui hurlait sur le même passage trois semaines plus tôt.

Si on réussit ce moment-là, l'app a une raison d'exister. Toutes les décisions doivent le servir.

## Principes

1. **On ne lit pas dans l'app.** Le livre est ailleurs : papier, liseuse ou audio. L'app sert uniquement à réagir et à découvrir les réactions des autres.
2. **Réagir en un geste.** On a un livre dans les mains : un appui sur un emoji ou quelques secondes de vocal, puis on reprend sa lecture. Tout ce qui ajoute de la friction (choisir son chapitre, choisir qui voit la réaction…) doit avoir une valeur par défaut.
3. **La chronologie du livre est sacrée.** On ne voit jamais une réaction placée plus loin que l'endroit où on en est. C'est la règle de base du produit, pas une option.
4. **Pas besoin de lire en même temps.** Il n'y a pas de groupe qui démarre ensemble : chacun lit quand il veut, et retrouve les réactions de ses amis, qu'elles datent d'hier ou d'il y a deux ans.
5. **Ce n'est ni un réseau social, ni une messagerie.** On capte des réactions au livre. Pour discuter, il y a WhatsApp.

## Fonctionnement

### Les livres

- Un livre est identifié par son titre, son auteur et son ISBN, avec si possible une couverture et un résumé.
- Ces données viennent de bases publiques (Google Books, Open Library). On ne les invente pas.
- On cherche un livre par son titre ou son auteur, puis on l'ajoute par son ISBN (choisi dans la recherche, ou lu sur le code-barres). Le premier lecteur qui ajoute un livre le crée pour tout le monde : les suivants retrouvent le même, et donc les mêmes réactions.
- Ces bases ne donnent quasiment jamais la liste des chapitres : le découpage est un sujet à part (voir plus bas).

### Se repérer dans le livre

- **Le repère, c'est le chapitre.** C'est le seul repère commun au papier, à la liseuse et à l'audio, et il est quasiment identique d'une édition à l'autre. La page varie selon l'édition et le pourcentage n'existe pas sur papier.
- **La position est un état que l'app connaît**, pas une information à donner à chaque réaction : « je suis au chapitre 12 ».
- On avance avec un bouton **« Chapitre terminé »**. Ce bouton **débloque les réactions des autres** sur le chapitre qu'on vient de finir : mettre à jour sa progression et vivre le moment magique, c'est le même geste.
- On peut terminer **plusieurs chapitres d'un coup** (longue session de lecture), mais **jamais reculer** : les réactions débloquées ont déjà été vues.
- Un bouton **« Livre terminé »** clôt la lecture et débloque toutes les réactions du livre.
- Une réaction se place **automatiquement** au chapitre en cours. On peut aussi la placer au **chapitre qu'on vient de terminer**, pour réagir à sa fin. Pas plus loin en arrière : une réaction écrite au chapitre 20 mais placée au chapitre 5 pourrait spoiler ceux qui n'en sont qu'au chapitre 6. Si on a oublié d'avancer, on avance d'abord.

### Le découpage en chapitres

En V1, **un chapitre est un simple numéro**. Pas besoin de connaître le nombre total de chapitres à l'avance.

Pistes pour plus tard :

- **Découpage partagé par livre**, façon wiki : un lecteur propose un découpage (prologue, parties, interludes, épilogue), les suivants le réutilisent et le corrigent. Nécessaire dès que des inconnus réagissent sur le même livre.
- **Découpage construit en lisant** : le lecteur le plus avancé nomme les chapitres au fur et à mesure.
- **Photo de la table des matières** : l'app reconnaît le texte et propose le découpage.
- **Repère à l'intérieur d'un chapitre** (début, milieu, fin) pour les chapitres très longs.

### Les réactions

- Trois types : **emoji**, **texte**, **vocal**.
  - **Emoji** : une palette fermée de 5 émotions (❤️ 😂 😱 😭 😡), pour pouvoir un jour compter les réactions par émotion.
  - **Texte** : 1 000 caractères maximum.
  - **Vocal** : 3 minutes maximum.
- On peut réagir **pendant** la lecture ou **à la fin d'une session** : dans les deux cas, la réaction se place là où on en est, donc sans risque de spoil.
- **Pas de fil de discussion** sous une réaction.
- On peut **réagir à une réaction** avec un emoji (« pareil ! », 😂).
- Pour vraiment répondre, **la réponse devient sa propre réaction, placée là où on en est**, avec un lien vers la réaction d'origine. Ainsi, une réponse écrite depuis le chapitre 20 à une réaction du chapitre 5 ne spoile personne : elle n'est visible qu'à partir du chapitre 20.

### Qui voit quoi

**La règle centrale :** je vois une réaction si son auteur m'y a donné accès **ET** si j'ai terminé le chapitre où elle est placée.

Les réactions d'un chapitre ne s'affichent qu'une fois ce chapitre **terminé**, car une réaction « au chapitre 12 » peut parler de la toute fin du chapitre 12. Bonus : les grandes révélations tombant souvent en fin de chapitre, c'est pile le bon moment pour les découvrir.

Niveaux de visibilité d'une réaction, du plus restreint au plus large :

| Niveau | Description | Version |
|---|---|---|
| Moi seul | Journal de lecture privé : se réécouter plus tard, ou réagir sans filtre et partager ensuite | V1 |
| Mes amis | Tous mes amis | V1 |
| Personnes choisies | Via des listes créées une fois (« Les lectrices », « Ma sœur et moi »), pas en cochant des noms à chaque réaction | V2 |
| Public | Tous les lecteurs du livre | Plus tard |

- Une **visibilité par défaut** est réglée une fois. On ne la change à la réaction que si on le souhaite.
- La visibilité est **rétroactive** : quand j'ajoute un ami, il voit mes réactions passées (selon leur visibilité). C'est tout l'intérêt de l'app.
- On peut **changer la visibilité** d'une réaction ou la **supprimer** après coup.

### Les amis

- Relation d'**amitié** entre deux comptes.
- Pas d'abonnements à sens unique pour l'instant : on ne veut pas transformer l'app en réseau social.
- **On ajoute un ami avec son code ami** (« K7QM-4XPA »), qu'il nous a donné lui-même, par message par exemple. Il n'y a pas de recherche de personnes : personne ne peut vous trouver sans que vous ayez partagé votre code.
- **Le code envoie une demande, que l'autre accepte ou refuse.** Un code qui circulerait plus loin que prévu ne fait donc entrer personne sans votre accord. Si l'autre vous avait déjà envoyé une demande, envoyer la vôtre l'accepte directement.
- Refuser une demande, annuler la sienne ou retirer un ami : dans tous les cas, le lien disparaît, et les réactions de chacun redeviennent invisibles pour l'autre.

### Les moments forts

- **Le déblocage** : terminer un chapitre et découvrir les réactions des amis.
- **« Ton amie vient de commencer ce livre »** : « Manon vient de commencer *Le Comte de Monte-Cristo*. Elle va découvrir tes 52 réactions. » Ça donne envie de faire lire ses livres préférés à ses amis, et c'est un moyen naturel de faire venir de nouveaux utilisateurs.

## Les concepts principaux

| Concept | Ce qu'il porte |
|---|---|
| **Utilisateur** | Son compte, ses amitiés, sa visibilité par défaut |
| **Livre** | Titre, auteur, ISBN, couverture, résumé (le découpage viendra plus tard) |
| **Lecture** | Un utilisateur sur un livre : sa position (dernier chapitre terminé) |
| **Réaction** | Auteur, livre, chapitre, type (emoji, texte, vocal), contenu, visibilité, éventuelle réaction d'origine |
| **Amitié** | Lien entre deux utilisateurs |

## Périmètre

### V1 : le cœur

- Compte avec connexion Google
- Recherche et ajout d'un livre depuis une base publique
- Démarrer une lecture, avancer chapitre par chapitre
- Réactions emoji, texte et vocal, placées automatiquement au chapitre en cours
- Visibilité « Moi seul » et « Mes amis », avec une valeur par défaut
- Ajouter des amis
- Déblocage des réactions des amis à la fin de chaque chapitre
- Application iPhone

### V2

- Listes de personnes choisies
- Notification « ton amie vient de commencer un livre que tu as lu »
- Comptes propres à l'app (email et mot de passe), autres modes de connexion
- Signalement et blocage (exigés par Apple pour publier une app où les utilisateurs créent du contenu)

### Plus tard

- Réactions publiques et modération
- Détection de la langue des réactions (texte et vocal), pour trier les réactions publiques
- Découpage partagé par livre
- Courbe des émotions du livre : la répartition des réactions au fil des chapitres, à revivre une fois le livre fini (attention à ne pas spoiler)
- Photo de la table des matières
- Espace « débrief » une fois le livre terminé
- Abonnements

## Questions ouvertes

- **Prologue, épilogue, parties** : comment les gérer en V1 avec un simple numéro de chapitre ? (Chapitre 0 pour le prologue ?)
- **Abonnements** : utiles un jour, notamment avec les réactions publiques ? On verra plus tard.
- **Relire un livre** : nouvelle lecture qui repart du chapitre 1, ou reprise de l'ancienne ?
- **Anti-spoil hors de la règle de base** : contenu des notifications, aperçus, courbe des émotions.
- **Plusieurs éditions d'un même livre** : un livre est aujourd'hui une édition (un ISBN). Deux amies qui lisent « L'Étranger » en poche et en grand format ont deux livres différents, et ne voient donc pas leurs réactions respectives. Faut-il regrouper les éditions d'une même œuvre ? Les chapitres sont presque toujours identiques d'une édition à l'autre ; Open Library connaît d'ailleurs ce regroupement (« works »).

## L'existant

D'après nos connaissances, non vérifiées à ce stade :

- **The StoryGraph** propose des « Buddy Reads » : des commentaires placés à une page ou un pourcentage, qui ne s'affichent que quand les autres y arrivent. C'est le plus proche du concept.
- **Fable** propose des clubs de lecture avec des discussions découpées par étapes.
- **Goodreads** permet de commenter sa progression, de façon basique.
- **Babelio, Gleeph, Booknode** (France) sont plutôt des catalogues et des réseaux sociaux de lecteurs.

Ce qui différencie SharedBook :

- **L'émotion brute plutôt que la critique**, avec le vocal comme réaction principale.
- **La réaction en un geste**, pensée pour quelqu'un qui a un livre dans les mains.
- **L'intimité des amis** plutôt qu'un réseau public.
- **Aucune contrainte de calendrier** : les réactions d'un ami restent là, même des années plus tard.

## Contexte du projet

- Projet vitrine destiné à GitHub, avec un objectif fort : **du C# propre et une belle architecture**.
- Application mobile, **iPhone** d'abord.
- On construit les bases d'abord, puis on élargit.
