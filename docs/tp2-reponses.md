# TP2 – Entity Framework Core et CRUD : réponses

Projet : `AspCoreFirstApp` (.NET 10, EF Core 10, SQL Server 2022, MongoDB 8).

## Lancement

SQL Server et MongoDB tournent dans Docker. `<password>` est à remplacer par un mot de passe au choix.

```bash
docker run -d --name sqlserver -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=<password>' \
  -p 1433:1433 -v sqlserver-data:/var/opt/mssql mcr.microsoft.com/mssql/server:2022-latest
docker run -d --name mongodb -p 127.0.0.1:27017:27017 -v mongodb-data:/data/db mongo:8

dotnet tool restore
cd AspCoreFirstApp
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  'Server=localhost,1433;Database=CinemaDb;User Id=sa;Password=<password>;TrustServerCertificate=True'
dotnet user-secrets set "ConnectionStrings:DefaultConnection2" \
  'Server=localhost,1433;Database=RentalDb;User Id=sa;Password=<password>;TrustServerCertificate=True'

dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run --launch-profile http      # http://localhost:5272/Movie
```

Les chaînes de connexion SQL Server contiennent un mot de passe : elles sont dans les user-secrets et non dans `appsettings.json`.

## 1. Code First, migrations et seed

| Migration (catalogue) | Contenu |
|---|---|
| `InitialCreate` | tables `Movies` et `Genres` |
| `SeedGenres`, `SeedMovies` | données initiales (`HasData`) |
| `AddGenreToMovie` | colonne `GenreId`, index et clé étrangère |
| `AddIsAvailableToMovie` | colonne `IsAvailable` |

EF Core déduit la relation Genre–Movie par convention, à partir de `GenreId`, `Genre` et `Movies`. Comme `GenreId` est un `int` non nullable, la relation est obligatoire et la suppression est en cascade par défaut : supprimer un genre supprimerait ses films.

## 2. CRUD de Movie : ce qu'EF Core envoie à la base

| Action | Code | SQL |
|---|---|---|
| Index | `Include(m => m.Genre)` | `INNER JOIN [Genres]` |
| Edit | `FindAsync`, copie des champs, `SaveChangesAsync` | `UPDATE [Movies] SET [GenreId] = @p0` : seule la colonne modifiée |
| Delete | `Remove`, `SaveChangesAsync` | `DELETE` |

**Sécurité des formulaires**

- `[ValidateAntiForgeryToken]` : un POST sans jeton est rejeté (400).
- `[Bind("Name,GenreId")]` : les autres champs envoyés, comme `Id` ou `IsAvailable`, ne sont pas copiés dans le film.
- `[FromRoute] int id` sur les POST Edit et Delete : `[Bind]` ne protège pas le paramètre `id`. Sans `[FromRoute]`, un champ de formulaire `Id` est prioritaire sur l'URL. Lors d'un test, un POST sur `/Movie/Edit/3` avec `Id=1` modifiait le film 1.
- Le genre reçu est vérifié côté serveur, car la liste déroulante peut être contournée.

## 3. Tri et pagination

`/Movie?sortOrder=genre&page=2&pageSize=2` exécute deux requêtes : un `SELECT COUNT(*)`, puis la page demandée.

```sql
SELECT [m].[Id], [m].[GenreId], [m].[Name], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
ORDER BY [g].[Name], [m].[Id]
OFFSET @p ROWS FETCH NEXT @p ROWS ONLY
```

- Le tri et le découpage sont faits par SQL Server : la requête LINQ n'est envoyée qu'au `ToListAsync()`.
- Le second critère `Id` rend l'ordre stable quand plusieurs films ont le même genre. Sans lui, un film pourrait apparaître sur deux pages.
- `pageSize` est limité entre 1 et 50, et `page` entre 1 et la dernière page.

## 4. Partie avancée : un deuxième DbContext

`ApplicationDbContext` utilise la base `CinemaDb`. `RentalDbContext` utilise la base `RentalDb`, avec le schéma `rental`. Chaque base a sa propre table `__EFMigrationsHistory`.

**Commandes.** Sans `--context`, `dotnet ef` répond « More than one DbContext was found ».

**Intégrité.** `Rental.CustomerId` a une vraie clé étrangère. `Rental.MovieId` désigne un film d'une autre base : c'est une référence logique.

| Insertion dans `rental.Rentals` | Résultat |
|---|---|
| Client inexistant (`CustomerId = 999`) | refusée par la clé étrangère (erreur 547) |
| Film inexistant (`MovieId = 999`) | **acceptée** |

**Conséquences**

- L'application doit vérifier elle-même que le film existe.
- `Include` ne peut pas charger le film d'une location : il faut deux requêtes.
- Deux `SaveChanges`, un par contexte, font deux transactions séparées. Si la seconde échoue, la première reste validée.

## 5. Partie avancée : MongoDB pour les avis

L'application lit les avis avec le pilote officiel `MongoDB.Driver`, sans EF Core. `GET /Review/ByMovie/1` renvoie les avis du film 1 en JSON. Exemple d'avis à insérer pour tester :

```bash
docker exec mongodb mongosh CinemaReviews --eval 'db.reviews.insertMany([
  { movieId: 1, rating: 5, comment: "Génial" },
  { movieId: 1, rating: 2, tags: ["long"], spoiler: true, language: "fr" }])'
```

### Quels changements avez-vous notés ?

| | SQL Server + EF Core | MongoDB |
|---|---|---|
| **Schéma** | Fixe, imposé par la base | Souple : les deux avis ci-dessus ont des champs différents |
| **Création** | `CREATE TABLE` par migration | Base et collection créées à la première insertion |
| **Contrôle des types** | Par la base | Aucun par défaut : `rating: "abc"` a été accepté |
| **Relations** | Clés étrangères, `Include` | Pas de clé étrangère : un avis sur le film 999 a été accepté |
| **Transactions** | Chaque `SaveChanges` est une transaction | Écriture d'un document atomique. Sur plusieurs documents, il faut un replica set |
| **Migrations** | `dotnet ef`, historique versionné | Aucun outil intégré au pilote |
| **Écriture** | `Add`, puis `SaveChanges` (change tracker) | `InsertOneAsync`, envoyé immédiatement |
| **Durée de vie** | `DbContext` : Scoped | `MongoClient` : Singleton, car il est thread-safe et gère le pool de connexions |

**Schéma.** Il ne disparaît pas, il passe de la base au code. La classe `Review` décrit les champs connus, et `[BsonExtraElements]` recueille les autres (`spoiler`, `language`). Sans cet attribut, le pilote lève une exception quand il lit un champ inconnu.

**Transactions.** Une transaction a été tentée sur le serveur du TP, qui n'est pas un replica set. Elle échoue et rien n'est enregistré :

```
This MongoDB deployment does not support retryable writes.
```

**Migrations.** Ajouter un champ ne demande aucune migration, mais les anciens documents ne sont pas modifiés. Le code doit donc accepter les deux formes, ou un script doit mettre à jour les documents existants.

**Index.** Sans index sur `movieId`, MongoDB parcourt toute la collection (`COLLSCAN` dans `explain()`). EF Core, lui, crée automatiquement un index sur les clés étrangères.

### Conclusion

MongoDB convient aux avis : leur structure varie, ils sont surtout lus et ont peu de relations. Le catalogue et les locations restent dans SQL Server, car ils ont besoin de clés étrangères, de contraintes et de transactions.
