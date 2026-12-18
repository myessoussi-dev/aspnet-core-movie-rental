# TP1 – ASP.NET Core MVC et systèmes de routage : réponses

Projet : `AspCoreFirstApp` (.NET 10, ASP.NET Core MVC).
Lancement : `cd AspCoreFirstApp && dotnet run`, puis `http://localhost:5272/Movie`.

## 1. Systèmes de routage

### Question 1 – Action `ByRelease` sur `/Movie/released/2020/03`

**Routage conventionnel** (`Program.cs`) : une route dédiée, déclarée **avant** la route `default`.

```csharp
app.MapControllerRoute(
    name: "moviesByRelease",
    pattern: "Movie/released/{year}/{month}",
    defaults: new { controller = "Movie", action = "ByRelease" });
```

**Routage par attributs** (`MovieController`) :

```csharp
[HttpGet("released/{year}/{month}")]
public IActionResult ByRelease(int year, int month)
    => Content($"Movies released in {year}/{month}");
```

Les segments `{year}` et `{month}` sont liés aux paramètres de l'action **par leur nom**.

### Question 2 – Test sans le mois

| URL | Résultat |
|---|---|
| `/Movie/released/2020/03` | 200 : `Movies released in 2020/3` |
| `/Movie/released/2020` | **404** |

Le pattern exige quatre segments. `/Movie/released/2020` n'en contient que trois : aucune route ne correspond et l'action n'est pas appelée.

Pour rendre `month` optionnel, il faut deux modifications :

- dans la route, `{month?}` : le segment peut être absent ;
- dans l'action, `int? month` : un mois absent vaut `null`. Avec `int`, il vaudrait `0`, qu'on ne pourrait pas distinguer d'une vraie valeur.

```csharp
public IActionResult ByRelease(int year, int? month)
    => month is null
        ? Content($"Movies released in {year} (whole year)")
        : Content($"Movies released in {year}/{month:D2}");
```

### Question 3 – Contraintes de type

```
released/{year:int:length(4)}/{month:int:range(1,12)?}
```

Le marqueur optionnel `?` se place après les contraintes.

| URL | Avant les contraintes | Après |
|---|---|---|
| `/Movie/released/2020/03` | 200 | 200 |
| `/Movie/released/2020` | 404 | 200 (année entière) |
| `/Movie/released/2020/abc` | 200, `month = 0` (échec de liaison silencieux) | **404** |
| `/Movie/released/2020/13` | 200 | **404** |
| `/Movie/released/20/05` | 200 | **404** |

Une contrainte non respectée empêche la route de correspondre. La requête est donc rejetée en 404 avant d'atteindre l'action, au lieu de recevoir une valeur par défaut.

### Question 4 – Routage par attributs pour `Index`, `Edit` et `ByRelease`

```csharp
[Route("Movie")]
public class MovieController : Controller
{
    [HttpGet("")]
    [HttpGet("Index")]
    public IActionResult Index() { ... }

    [HttpGet("Edit/{id:int}")]
    public IActionResult Edit(int id) { ... }

    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month) { ... }
}
```

Une action qui porte un attribut de route n'est plus joignable par une route conventionnelle. La route `moviesByRelease` de `Program.cs` a donc été désactivée (elle reste en commentaire dans le fichier).

**Faut-il ajouter `app.MapControllers()` ?** Les deux configurations ont été testées :

| Configuration de `Program.cs` | `/Movie` (attributs) | `/Customer/CustomerDetails/2` (convention) | `/` |
|---|---|---|---|
| `MapControllerRoute(...)` seul | 200 | 200 | 200 |
| `MapControllers()` seul | 200 | 404 | 404 |

**Conclusion :**

- `MapControllerRoute` enregistre les routes conventionnelles **et** les contrôleurs routés par attributs ;
- `MapControllers()` n'enregistre **que** les routes par attributs.

Dans ce projet, qui mélange les deux approches (`MovieController` par attributs, `CustomerController` par convention), `MapControllers()` n'est donc pas nécessaire. On l'utilise seul dans une API REST qui n'a aucune route conventionnelle.

**Comparaison des deux approches :**

| Critère | Routage par attributs | Routage conventionnel |
|---|---|---|
| Lisibilité | L'URL est visible au-dessus de l'action | Il faut consulter `Program.cs` |
| Granularité | URL sur mesure par action (segments littéraux, plusieurs paramètres) | Une forme unique `{controller}/{action}/{id?}`, sauf à ajouter des routes spécifiques |
| Maintenance | Changer un préfixe oblige à modifier chaque contrôleur concerné | Une règle centrale, modifiée en un seul endroit |
| Verbosité | Un attribut par action | Les nouvelles actions sont routées sans rien écrire |
| Ordre | Pas d'ordre à gérer | L'ordre de déclaration des routes compte |
| Cas d'usage | API REST, URL personnalisées | Applications MVC avec vues, URL homogènes |

## 2. Contrôleurs, modèles et ViewModel

### Question 5 – `MovieCustomerViewModel`

```csharp
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
```

L'action `CustomerController.ByMovie(int id)` (`/Customer/ByMovie/1`) charge le film, puis les clients qui l'ont réservé. Les réservations sont une liste statique de couples `(MovieId, CustomerId)`. La vue `Views/Customer/ByMovie.cshtml` déclare `@model MovieCustomerViewModel` et affiche le nom du film suivi de la liste des clients.

**Pourquoi ne peut-on pas utiliser `@model Movie` et `@model List<Customer>` dans la même vue ?** Une vue Razor n'a qu'un seul type de modèle, car le contrôleur ne lui transmet qu'un seul objet (`return View(model)`). Une seconde directive `@model` provoque une erreur de compilation.

**Quel problème le ViewModel résout-il ?** Il regroupe dans un seul objet fortement typé toutes les données dont un écran a besoin, même si elles viennent de plusieurs modèles. Il évite aussi d'utiliser `ViewBag` ou `ViewData`, qui ne sont pas typés et ne sont pas vérifiés à la compilation. Il découple enfin la vue des entités du domaine : la vue ne reçoit que ce qu'elle affiche.

## 3. Récupération d'un client par son Id

### Question 6 – `CustomerDetails(int id)`

```csharp
public IActionResult CustomerDetails(int id)
{
    var customer = InMemoryData.Customers.FirstOrDefault(c => c.Id == id);
    return Content(customer is null ? "Client introuvable" : customer.Name ?? "");
}
```

| URL | Réponse |
|---|---|
| `/Customer/CustomerDetails/2` | `Youssef Trabelsi` |
| `/Customer/CustomerDetails/99` | `Client introuvable` |

La liste est déclarée `static` (`Data/InMemoryData.cs`) : un contrôleur est instancié à chaque requête, la liste doit donc être partagée au niveau de l'application.

### Question 7 – Interfaces liste et détails

- **Liste** (`/Movie`, `Views/Movie/Index.cshtml`) : tableau centré (`margin: auto`), cellules espacées (`padding`), lignes alternées (`nth-child(odd)`), colonnes ID, Nom et Image. Chaque nom est un lien vers les détails du film.
- **Détails** (`/Movie/Details/{id}`, `Views/Movie/Details.cshtml`) : vignette à gauche et fiche à droite (`display: flex`). Les libellés et les valeurs sont alignés par une grille à deux colonnes. Un Id inconnu renvoie 404.

Le lien entre les deux pages est généré par un tag helper :

```cshtml
<a asp-action="Details" asp-route-id="@movie.Id">@movie.Name</a>
```

Il produit `href="/Movie/Details/1"` à partir de la route déclarée sur l'action, sans URL écrite en dur.
