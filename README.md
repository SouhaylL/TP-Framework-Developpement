# TP2 : Entity Framework Core, CRUD, deux DbContext et MongoDB

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-9.0-512BD4)
![MySQL](https://img.shields.io/badge/MySQL%20%2F%20MariaDB-Pomelo-4479A1?logo=mysql&logoColor=white)
![MongoDB](https://img.shields.io/badge/MongoDB-Driver%203.x-47A248?logo=mongodb&logoColor=white)

Application ASP.NET Core MVC de gestion de films. Elle illustre trois façons de persister des données dans un même projet : un catalogue relationnel (Movie, Genre), une base de location séparée (Customer, Rental) et une base NoSQL pour les avis clients (MongoDB).

> Cliquez sur les titres de la section [Réalisation par partie](#réalisation-par-partie) pour déplier le détail de chaque question du sujet (code, commandes, justification).

## Sommaire

1. [Objectif](#objectif)
2. [Prérequis](#prérequis)
3. [Démarrage rapide](#démarrage-rapide)
4. [Architecture](#architecture)
5. [Réalisation par partie](#réalisation-par-partie)
6. [Routes](#routes)
7. [Difficultés rencontrées](#difficultés-rencontrées)
8. [Checklist de validation](#checklist-de-validation)
9. [Auteur](#auteur)

## Objectif

| Partie du sujet | Ce qui est réalisé | Fichiers principaux |
|---|---|---|
| I. Modèles | Entités `Movie`, `Genre`, `Customer` | `Models/` |
| II. Migrations Code First | `ApplicationdbContext`, chaîne de connexion, migrations | `Models/ApplicationDbContext.cs`, `Program.cs`, `Migrations/` |
| III. Contrôleurs et vues | `GenreController` (Index, Create), `MovieController` lié à la base | `Controllers/`, `Views/` |
| C'est à vous | Edit, Delete, tri dynamique, pagination, relation Genre-Movie | `MovieController.cs`, `Views/Movie/` |
| Avancée 1 | Deuxième `DbContext` pour la location, `IsAvailable` | `Models/RentalDbContext.cs`, `Rental.cs` |
| Avancée 2 | Connexion MongoDB pour les avis | `Models/Review.cs`, `Controllers/ReviewController.cs` |

## Prérequis

| Outil | Version utilisée | Remarque |
|---|---|---|
| SDK .NET | 10 | `dotnet --version` |
| `dotnet-ef` | compatible EF Core 9 | `dotnet tool install --global dotnet-ef` |
| MySQL / MariaDB | XAMPP | Le sujet utilise SQL Server (LocalDB). LocalDB n'étant pas installé, MySQL est utilisé via Pomelo. Le code EF Core et les migrations restent les mêmes, seul le fournisseur change (`UseMySql` à la place de `UseSqlServer`). |
| MongoDB Community Server | 9.x | Service local sur le port 27017. MongoDB Compass est utile pour visualiser les données. |

## Démarrage rapide

```powershell
git clone <url-du-depot>
cd <dossier-du-depot>
```

**1. Configurer `appsettings.json`.** Adapter le port et le mot de passe MySQL (3306 par défaut, 3307 sur ma machine) :

```json
"ConnectionStrings": {
  "DefaultConnection":  "Server=localhost;Port=3306;Database=CatalogDatabaseTP2;User=root;Password=",
  "DefaultConnection2": "Server=localhost;Port=3306;Database=RentalDatabaseTP2;User=root;Password="
},
"MongoDb": {
  "ConnectionString": "mongodb://127.0.0.1:27017",
  "DatabaseName": "ReviewsDb"
}
```

**2. Démarrer MySQL et MongoDB**, puis créer les deux bases. Les migrations sont déjà dans le dépôt : seule la commande `update` est nécessaire, et chaque base est créée automatiquement.

```powershell
dotnet ef database update --context ApplicationdbContext
dotnet ef database update --context RentalDbContext
```

**3. Lancer l'application :**

```powershell
dotnet run
```

Ouvrir l'adresse affichée dans le terminal (par exemple `http://localhost:5128`).

<details>
<summary><b>Données de test (à coller dans phpMyAdmin et Compass)</b></summary>

Dans la base `movie_catalog_tp2`, onglet **SQL** (exécuter d'abord les genres, puis les films) :

```sql
INSERT INTO genres (Id, Name) VALUES
('84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 'Action'),
('79e6f638-d7e7-4f63-8365-f172cb925381', 'Drame'),
('3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 'Science-fiction');

INSERT INTO movies (Name, GenreId, IsAvailable) VALUES
('Inception',         '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1),
('Gladiator',         '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 1),
('Interstellar',      '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1),
('The Matrix',        '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1),
('Blade Runner 2049', '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c', 1),
('Heat',              '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285', 1),
('Le Parrain',        '79e6f638-d7e7-4f63-8365-f172cb925381', 1);
```

Dans Compass, base `ReviewsDb`, collection `reviews`, **Add Data** puis **Insert document** (deux structures volontairement différentes) :

```json
{ "MovieId": 4, "CustomerId": 1, "Rating": 5, "Comment": "Excellent", "Tags": ["culte", "twist"] }
```

```json
{ "MovieId": 4, "CustomerId": 2, "Rating": 3, "spoiler": true, "platform": "mobile" }
```

</details>

## Architecture

```mermaid
flowchart LR
    App["Application ASP.NET Core MVC"]
    C[("movie_catalog_tp2<br/>MySQL")]
    R[("movie_rental_tp2<br/>MySQL")]
    M[("ReviewsDb<br/>MongoDB")]
    App -->|"ApplicationdbContext (EF Core)"| C
    App -->|"RentalDbContext (EF Core)"| R
    App -->|"MongoDB.Driver"| M
```

```mermaid
erDiagram
    GENRE ||--o{ MOVIE : contient
    CUSTOMER ||--o{ RENTAL : effectue
    GENRE {
        guid Id PK
        string Name
    }
    MOVIE {
        int Id PK
        string Name
        guid GenreId FK
        bool IsAvailable
    }
    CUSTOMER {
        int Id PK
        string Name
    }
    RENTAL {
        int Id PK
        int MovieId
        int CustomerId FK
        datetime RentedAt
    }
```

`Rental.MovieId` et `Review.MovieId` sont des **références logiques** : le film se trouve dans une autre base, et une clé étrangère ne peut pas traverser deux bases.

```text
Controllers/   GenreController, MovieController, ReviewController, HomeController
Models/        Movie, Genre, Customer, Rental, Review, MovieCustomerViewModel,
               ApplicationDbContext (catalogue), RentalDbContext (location)
Migrations/    Catalog/ (InitialCreate)   Rental/ (InitialRental)
Views/         Genre/ (Index, Create)   Movie/ (Index, Create, Edit, Delete, Details)
Program.cs     Enregistrement des deux DbContext et du client MongoDB
```

## Réalisation par partie

<details>
<summary><b>I. Création des modèles</b></summary>

Trois entités avec `Id` et `Name`. `Genre` utilise un `Guid` comme identifiant, `Movie` et `Customer` un `int`.

```csharp
public class Genre
{
    public Guid Id { get; set; }
    public string? Name { get; set; } = string.Empty;
    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}

public class Movie
{
    public int Id { get; set; }
    public string? Name { get; set; } = string.Empty;

    public Guid GenreId { get; set; }   // clé étrangère : même type que Genre.Id
    public Genre? Genre { get; set; }

    public bool IsAvailable { get; set; } = true;
}
```

</details>

<details>
<summary><b>II. Migrations EF Core (approche Code First)</b></summary>

1. Packages : `Microsoft.EntityFrameworkCore` 9, `.Design`, `.Tools` et `Pomelo.EntityFrameworkCore.MySql` 9.
2. Chaîne de connexion dans `appsettings.json` (voir plus haut).
3. Contexte du catalogue :

```csharp
public class ApplicationdbContext : DbContext
{
    public ApplicationdbContext(DbContextOptions<ApplicationdbContext> options) : base(options) { }

    public DbSet<Movie>? movies { get; set; }
    public DbSet<Genre> genres { get; set; }
}
```

4. Enregistrement dans `Program.cs`, avant `builder.Build()` :

```csharp
builder.Services.AddDbContext<ApplicationdbContext>(options =>
    options.UseMySql(connectionString,
        Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(connectionString)));
```

5. Migration :

```powershell
dotnet ef migrations add InitialCreate --context ApplicationdbContext --output-dir Migrations/Catalog
dotnet ef database update --context ApplicationdbContext
```

Le constructeur prend `DbContextOptions<ApplicationdbContext>` (générique) : avec plusieurs contextes, la version non générique provoque une erreur.

</details>

<details>
<summary><b>III. Contrôleurs et vues</b></summary>

- `MovieController` reçoit `ApplicationdbContext` par injection de dépendances. `Index` lit `_db.movies.Include(m => m.Genre)`. `Details` lit le film en base (`FirstOrDefaultAsync` avec `Include`) puis l'envoie à la vue dans un `MovieCustomerViewModel`. La liste de clients est vide : le TP2 ne définit aucune relation entre Movie et Customer.
- `GenreController` : `Index` (liste) et `Create` (GET puis POST).
- Le POST de `Create` est protégé par `[ValidateAntiForgeryToken]`. Cet attribut protège contre le **CSRF** (et non contre le XSS comme l'écrit le sujet) : le jeton est inséré par le tag helper `<form asp-action>`. Le XSS est géré par l'encodage automatique de Razor.

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(Genre genre)
{
    if (!ModelState.IsValid) return View(genre);
    _db.genres.Add(genre);
    await _db.SaveChangesAsync();
    return RedirectToAction(nameof(Index));   // PRG : évite le double envoi
}
```

</details>

<details>
<summary><b>C'est à vous : Edit, Delete, scaffolding, tri, pagination, relation</b></summary>

**Relation 1-N en Code First.** Une collection côté `Genre`, une clé étrangère et une navigation côté `Movie`. EF Core détecte la relation par convention grâce aux noms `GenreId`, `Genre` et `Movies`, sans Fluent API.

**CRUD complet.**

| Action | Détail |
|---|---|
| Create | Liste déroulante des genres (`SelectList` remplie par `LoadGenres()`, `asp-items="ViewBag.GenreId"`). |
| Edit | GET pré-rempli, POST avec `[Bind("Id,Name,GenreId")]` puis `_db.Update(movie)`. |
| Delete | Page de confirmation (GET), puis suppression (POST sur `DeleteConfirmed`). Le formulaire pointe vers `DeleteConfirmed` car deux méthodes `Delete(int id)` auraient la même signature. |
| Index | Affiche le nom du genre grâce à `Include`. |

**Scaffolding.** Les vues `Edit` et `Delete` ont été générées avec `dotnet-aspnet-codegenerator`, puis adaptées (liste déroulante pour `GenreId`, action `DeleteConfirmed`). L'outil ne reconnaît que le fournisseur SQL Server : le package `Microsoft.EntityFrameworkCore.SqlServer` a été installé le temps de la génération, puis retiré.

**Tri dynamique et pagination.** `Index(string? sortOrder, int page = 1, int pageSize = 5)` :

```csharp
query = sortOrder switch
{
    "name"       => query.OrderBy(m => m.Name),
    "name_desc"  => query.OrderByDescending(m => m.Name),
    "genre"      => query.OrderBy(m => m.Genre!.Name),
    "genre_desc" => query.OrderByDescending(m => m.Genre!.Name),
    "id_desc"    => query.OrderByDescending(m => m.Id),
    _            => query.OrderBy(m => m.Id)
};

var total = await query.CountAsync();
var totalPages = (int)Math.Ceiling(total / (double)pageSize);
var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
```

`Skip` et `Take` sont traduits en `LIMIT/OFFSET` : seule la page demandée est lue dans la base. Un second clic sur un en-tête inverse l'ordre, et les liens Précédent et Suivant conservent le tri.

</details>

<details>
<summary><b>Avancée 1 : un deuxième DbContext</b></summary>

`ApplicationdbContext` reste le contexte du catalogue. `RentalDbContext` gère la location, avec sa propre base :

```csharp
public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();
}
```

`Movie.IsAvailable` (`= true`) a été ajouté au catalogue. Le sujet ajoute `HasDefaultSchema("rental")` : cette instruction n'est pas reprise, car dans MySQL un schéma est une base de données, et `RentalDbContext` a déjà la sienne.

Avec deux contextes, l'option `--context` est **obligatoire** dans toutes les commandes `dotnet ef`, sinon l'outil répond « More than one DbContext was found » :

```powershell
dotnet ef migrations add InitialRental --context RentalDbContext --output-dir Migrations/Rental
dotnet ef database update --context RentalDbContext
```

Chaque base a son propre historique `__EFMigrationsHistory`.

</details>

<details>
<summary><b>Avancée 2 : MongoDB pour les avis clients</b></summary>

Les avis ont une structure variable (note, commentaire, étiquettes, mention de spoiler...) et sont surtout lus : ils sont stockés dans MongoDB, le catalogue reste en SQL.

```csharp
public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }      // référence logique vers MySQL
    public int CustomerId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonExtraElements]
    public Dictionary<string, object>? Extra { get; set; }   // champs variables (spoiler, platform...)
}
```

Connexion dans `Program.cs` :

```csharp
var mongoClient = new MongoClient(builder.Configuration["MongoDb:ConnectionString"]);
builder.Services.AddSingleton<IMongoClient>(mongoClient);
builder.Services.AddSingleton(mongoClient.GetDatabase(builder.Configuration["MongoDb:DatabaseName"]));
```

`/Review/ByMovie/{movieId}` renvoie les avis d'un film en JSON.

**Quels changements avons-nous notés ?**

| Aspect | SQL (EF Core, MySQL) | MongoDB |
|---|---|---|
| Schéma | Fixe : colonnes et types déclarés, toute évolution passe par une migration. | Flexible : chaque document a ses champs, et la collection est créée à la première insertion. |
| Transactions | ACID sur plusieurs tables. | Atomique sur **un seul document** ; le multi-documents exige un replica set. Aucune transaction ne couvre MySQL et MongoDB à la fois. |
| Outils de migration | `dotnet ef migrations` et `database update`, historique dans la base. | Aucun équivalent intégré : l'évolution se gère dans le code (champ de version, scripts). |
| Relations | Clés étrangères et `Include`. | Pas de clé étrangère : `MovieId` est une référence logique, la cohérence est à la charge du code (supprimer un film ne supprime pas ses avis). |
| Accès aux données | `DbContext`, LINQ, suivi des changements. | Driver natif (`IMongoCollection`), sans suivi des changements. |

</details>

## Routes

| URL | Rôle |
|---|---|
| `/Genre` et `/Genre/Create` | Liste et création des genres |
| `/Movie` | Liste des films (tri : `?sortOrder=name`, pagination : `?page=2&pageSize=5`) |
| `/Movie/Create` | Création d'un film |
| `/Movie/Edit/{id}` | Modification |
| `/Movie/Delete/{id}` | Confirmation puis suppression |
| `/Movie/Details/{id}` | Détails d'un film |
| `/Movie/released/{année}/{mois?}` | Route du TP1 (attribute routing avec contraintes) |
| `/Review/ByMovie/{movieId}` | Avis MongoDB d'un film, en JSON |

## Difficultés rencontrées

| Problème | Cause et solution |
|---|---|
| Colonne `GenreId1` en trop dans la migration | `Movie.GenreId` était un `int` alors que `Genre.Id` est un `Guid` : une clé étrangère doit avoir le même type que la clé référencée. |
| `Unable to resolve service for type DbContextOptions` | Le constructeur doit prendre `DbContextOptions<TonContexte>`, et `AddDbContext` doit être appelé avant `builder.Build()`. |
| « More than one DbContext was found » | Deux contextes : ajouter `--context` à chaque commande `dotnet ef`. |
| `ServerVersion` ambigu (CS0104) | Le type existe dans `MongoDB.Driver` et dans EF Core : utiliser le nom complet `Microsoft.EntityFrameworkCore.ServerVersion`. |
| `@page` en erreur dans Razor (RZ3906) | `page` est une directive réservée : la variable a été renommée `currentPage`. |
| LocalDB introuvable (erreur 52) | LocalDB n'était pas installé : passage à MySQL avec Pomelo. |
| Le scaffolding réclame SQL Server | L'outil ne reconnaît que ce fournisseur : package installé temporairement, puis retiré. |
| Version d'EF Core en conflit avec Pomelo | Pomelo 9 exige EF Core 9.x : les packages EF sont fixés en `9.0.*`. |

## Checklist de validation

- [ ] `dotnet build` : 0 erreur
- [ ] Les deux bases MySQL existent, chacune avec son propre `__efmigrationshistory`
- [ ] `movies` contient `GenreId` (clé étrangère vers `genres`) et `IsAvailable`
- [ ] `rentals` n'a pas de clé étrangère vers `movies`, seulement vers `customers`
- [ ] `/Genre/Create` enregistre un genre et redirige vers la liste
- [ ] `/Movie/Create` propose la liste des genres
- [ ] La liste des films affiche le **nom** du genre, pas son Guid
- [ ] Tri sur Nom et Genre (le second clic inverse l'ordre)
- [ ] Pagination : 5 films par page, Précédent et Suivant désactivés aux extrémités, tri conservé
- [ ] `Edit` met à jour le nom et le genre
- [ ] `Delete` affiche une confirmation avant de supprimer
- [ ] `/Movie/released/2020/03` répond « Year: 2020, Month: 3 »
- [ ] `/Review/ByMovie/4` renvoie les avis MongoDB en JSON
- [ ] Les deux avis ont des structures différentes (`spoiler` et `platform` sous `extra`)

## Auteur

**Haddar Souhayl** : GL3/2, TP2 – Frameworks de développement.
