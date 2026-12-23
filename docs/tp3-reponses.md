# TP3 – Relations, seed et DbContext : réponses

Projet : `AspCoreFirstApp` (.NET 10, EF Core 10, SQL Server 2022, MongoDB 8).
Le lancement est décrit dans [tp2-reponses.md](tp2-reponses.md) ; les deux commandes `dotnet ef database update` créent et remplissent les bases.

## 1. Finalisation des bases

| Base | Contexte | Tables |
|---|---|---|
| `CinemaDb` | `ApplicationDbContext` | `Movies`, `Genres` |
| `RentalDb` | `RentalDbContext` | `rental.Customers`, `rental.MembershipTypes`, `rental.Rentals` |

`Customer` n'a jamais fait partie d'`ApplicationDbContext` : il n'y avait rien à retirer du catalogue.

**`Genre.Id` devient un `Guid`**, car le seed du TP3 utilise des Guid. La migration générée par EF Core (`AlterColumn` de `int` vers `uniqueidentifier`) échoue :

```
To change the IDENTITY property of a column, the column needs to be dropped and recreated.
```

`CatalogV2` a donc été réécrite à la main : elle supprime et recrée `Movies` et `Genres`. Les données de ces deux tables sont perdues.

**Choix du `DeleteBehavior`.** Pour une relation obligatoire, EF Core choisit `Cascade` par défaut. Les trois relations utilisent `Restrict` :

| Relation | Ce que ferait `Cascade` |
|---|---|
| Genre → Movie | Supprimer un genre supprimerait ses films |
| MembershipType → Customer | Supprimer un abonnement supprimerait ses clients |
| Customer → Rental | Supprimer un client effacerait son historique de locations |

Avec `Restrict`, SQL Server refuse la suppression (erreur 547).

## 2. Clients

### `Include` ou `Select`

SQL obtenu avec `ToQueryString()` (page `/Customer/CompareSql`) :

```sql
-- Include
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name], [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]

-- Select
SELECT [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

**Que remarque-t-on ?** La jointure est la même, mais `Include` lit toutes les colonnes des deux tables (7), alors que `Select` lit seulement les 4 affichées. Avec `Select`, `Include` est inutile : utiliser `c.MembershipType` dans la projection suffit à générer la jointure. La liste des clients utilise `Select`.

### Effet de `AsNoTracking()`

Le SQL ne change pas. La différence est dans la mémoire du `DbContext`, mesurée avec `ChangeTracker.Entries().Count()` après la requête `Include` :

| | Entités suivies |
|---|---|
| Avec `AsNoTracking()` | 0 |
| Sans | 4 (2 clients, 2 abonnements) |

Sans suivi, EF Core ne garde pas de copie des valeurs d'origine : la lecture est plus légère, mais modifier ces objets puis appeler `SaveChanges` n'aurait aucun effet. C'est adapté aux pages en lecture seule.

### Ce que produit `ModelState`

`ModelState` associe à chaque champ ses erreurs. `SelectMany` réunit toutes ces listes en une seule, affichée en haut du formulaire. Deux sortes d'erreurs y arrivent :

| Saisie | Type | Message |
|---|---|---|
| Nom vide | Validation (`[Required]`) | Le nom est obligatoire. |
| Email `abc` | Validation (`[EmailAddress]`) | L'adresse email n'est pas valide. |
| Abonnement `abc` | Liaison (texte dans un nombre) | La valeur « abc » n'est pas valide. |

Chaque message apparaît aussi à côté de son champ grâce à `asp-validation-for`. Le type d'abonnement est vérifié dans la base, car la liste déroulante peut être contournée.

## 3. Seed

- `SeedCatalog` : 3 genres lus dans `Data/Seed/genres.json`, 3 films.
- `SeedRental` : 3 types d'abonnement, 2 clients.

Le JSON est recopié dans la migration au moment de `migrations add`. Modifier le fichier ne change donc pas la base sans nouvelle migration.

**Écarts avec l'énoncé**

| Énoncé | Projet | Raison |
|---|---|---|
| `var Science-fiction = ...` | `var scienceFiction = ...` | Le tiret est interdit dans un identificateur C# |
| `<None Update="...genres.json">` | `<Content Update="...">` | Le SDK Web classe déjà les `.json` en `Content` : `None Update` n'a pas d'effet |

## 4. Films et location

**Ajout d'un film.** Le nom fait de 2 à 100 caractères et les messages sont en français. `IsAvailable` vaut `true` par défaut et n'est pas dans `[Bind]` : l'envoyer dans le formulaire n'a aucun effet. La liste affiche le nom du genre.

**Location.** `RentalService` réserve le film dans `CinemaDb`, puis enregistre la location dans `RentalDb`. L'action `Rent` (POST avec jeton) affiche le message retourné par le service. Le bouton « Louer » n'apparaît que si le film est disponible.

**Pourquoi l'opération n'est-elle plus atomique ?** Chaque `SaveChanges` valide sa propre transaction, dans sa propre base. Si la seconde échoue, la première est déjà validée et ne peut plus être annulée par un rollback.

| Problème | Solution | Test |
|---|---|---|
| Deux locations simultanées | Concurrence optimiste (`rowversion`) | 5 requêtes ayant toutes lu « disponible » : 1 location, 4 refus |
| Échec de la seconde écriture | Compensation : le film redevient disponible | Écriture bloquée par une contrainte : 0 location, film disponible |

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT INSERTED.[Version]
WHERE [Id] = @p1 AND [Version] = @p2;
```

La décision, ses alternatives et ses limites sont dans l'[ADR 0001](adr/0001-rent-movie-across-two-databases.md).

## 5. MongoDB : avis des clients

| Besoin | Méthode de `ReviewService` |
|---|---|
| Avis d'un film | `GetByMovieAsync` : `Find`, du plus récent au plus ancien |
| Ajouter un avis | `AddAsync` : `InsertOneAsync` |
| Note moyenne | `GetAverageRatingAsync` : agrégation `Match` puis `Group`, calculée par MongoDB |

`MovieController.Details` réunit les données des trois bases dans `MovieDetailsViewModel`.

- **Validation :** MongoDB ne contrôle rien par défaut. La note (1 à 5) est validée par `ReviewFormModel`, et l'existence du film est vérifiée dans SQL Server.
- **Index :** sans outil de migration, l'index sur `movieId` est créé par le code au démarrage. `explain()` passe de `COLLSCAN` à `IXSCAN`.
- **Panne :** si MongoDB ne répond pas en 3 secondes, la page affiche le film sans les avis.

### Comparaison des trois persistances

| | `CinemaDb` et `RentalDb` (EF Core) | MongoDB (pilote officiel) |
|---|---|---|
| **Schéma** | Fixe, contrôlé par la base | Souple, défini par la classe C# |
| **Relations** | Clés étrangères dans une base ; simple référence logique entre les deux bases | Aucune clé étrangère |
| **Transactions** | Une par `SaveChanges` et par base | Un document à la fois ; plusieurs documents demandent un replica set |
| **Migrations** | Un historique par contexte, `--context` obligatoire | Aucune |
| **Outillage** | `dotnet ef`, LINQ, change tracker | `mongosh`, agrégations, écriture immédiate |

## 6. Limites connues

- L'énoncé ne prévoit pas le retour d'un film : un film loué le reste.
- Supprimer un film loué est possible. Sa ligne `Rental` désigne alors un film qui n'existe plus.
- Si l'application s'arrête entre les deux écritures d'une location, le film reste bloqué (voir l'ADR).
- Un avis mal formé, inséré directement dans MongoDB, masque tous les avis du film.
