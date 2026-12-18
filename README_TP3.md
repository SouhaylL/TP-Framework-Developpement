# TP3 : Relations, Seed Data et DbContext (suite du TP2)

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-9.0-512BD4)
![MySQL](https://img.shields.io/badge/MySQL%20%2F%20MariaDB-Pomelo-4479A1?logo=mysql&logoColor=white)
![MongoDB](https://img.shields.io/badge/MongoDB-Driver%203.x-47A248?logo=mongodb&logoColor=white)

Application ASP.NET Core MVC de gestion de films qui compare **trois façons de persister des données** dans un même projet :

| Persistance | Contenu | Technologie |
|---|---|---|
| Catalogue relationnel | Films et genres | EF Core, `ApplicationdbContext`, MySQL |
| Location relationnelle | Clients, abonnements, locations | EF Core, `RentalDbContext`, MySQL (autre base) |
| NoSQL | Avis des clients | `MongoDB.Driver`, MongoDB |

Le projet contient le TP2 (CRUD des films et des genres, tri, pagination) et sa suite, le TP3.

> **Comment lire ce document.** Les titres de la section [Réalisation par partie](#réalisation-par-partie) se déplient : chaque question du sujet y a son code, ses commandes et sa justification. La section [Parcours de démonstration](#parcours-de-démonstration) donne un scénario pas à pas avec le résultat attendu à chaque étape, et la [Checklist de validation](#checklist-de-validation) permet de tout vérifier.

## Sommaire

1. [Ce que montre ce projet](#ce-que-montre-ce-projet)
2. [Prérequis](#prérequis)
3. [Démarrage rapide](#démarrage-rapide)
4. [Architecture](#architecture)
5. [Réalisation par partie](#réalisation-par-partie)
6. [Parcours de démonstration](#parcours-de-démonstration)
7. [Routes](#routes)
8. [Décisions de conception](#décisions-de-conception)
9. [Difficultés rencontrées](#difficultés-rencontrées)
10. [Limites et pistes d'amélioration](#limites-et-pistes-damélioration)
11. [Questions probables et réponses](#questions-probables-et-réponses)
12. [Checklist de validation](#checklist-de-validation)
13. [Auteur](#auteur)

## Ce que montre ce projet

| Objectif du sujet | Où le voir |
|---|---|
| Relations 1-N (convention et Fluent API) et choix du `DeleteBehavior` | `Models/ApplicationDbContext.cs`, `Models/RentalDbContext.cs` |
| Seed data avec `HasData` (règles et limites) | `OnModelCreating` des deux contextes, `Data/Seed/genres.json` |
| Deux `DbContext`, deux bases, deux historiques de migrations | `Migrations/Catalog/`, `Migrations/Rental/` |
| Opération sur deux bases non atomique, puis sécurisée | `Services/RentalService.cs` |
| Connexion à MongoDB et analyse des différences | `Services/ReviewService.cs`, `Controllers/ReviewController.cs` |

## Prérequis

| Outil | Version utilisée | Remarque |
|---|---|---|
| SDK .NET | 10 | `dotnet --version` |
| `dotnet-ef` | compatible EF Core 9 | `dotnet tool install --global dotnet-ef` |
| MySQL / MariaDB | XAMPP | Le sujet utilise SQL Server. LocalDB n'étant pas installé, MySQL est utilisé via Pomelo : `UseMySql` à la place de `UseSqlServer`. |
| MongoDB Community Server | 9.x | Service local sur le port 27017. |

Packages principaux : `Microsoft.EntityFrameworkCore` 9.0.*, `.Design`, `.Tools`, `Pomelo.EntityFrameworkCore.MySql` 9.0.0, `MongoDB.Driver` 3.x.

## Démarrage rapide

```powershell
git clone <url-du-depot>
cd <dossier-du-depot>
```

**1. Configurer `appsettings.json`.** Adapter le port et le mot de passe MySQL (3306 par défaut, 3307 sur ma machine) :

```json
"ConnectionStrings": {
  "DefaultConnection":  "Server=localhost;Port=3306;Database=TestDatabaseConnection;User=root;Password=",
  "DefaultConnection2": "Server=localhost;Port=3306;Database=RentalDatabase;User=root;Password="
},
"MongoDb": {
  "ConnectionString": "mongodb://127.0.0.1:27017",
  "DatabaseName": "ReviewsDb"
}
```

**2. Démarrer MySQL et MongoDB**, puis créer les deux bases. Les migrations sont dans le dépôt : seule la commande `update` est nécessaire. Le seed est inclus dans les migrations, donc **aucune donnée à saisir à la main** : trois genres, trois films, trois abonnements et deux clients sont créés automatiquement.

```powershell
dotnet ef database update --context ApplicationdbContext
dotnet ef database update --context RentalDbContext
```

**3. Lancer l'application :**

```powershell
dotnet run
```

Ouvrir l'adresse affichée dans le terminal (par exemple `http://localhost:5128`). La collection MongoDB `reviews` est créée toute seule au premier avis publié.

## Architecture

```mermaid
flowchart LR
    subgraph Web["Application ASP.NET Core MVC"]
        MC["MovieController"]
        CC["CustomerController"]
        RC["ReviewController"]
        RS["RentalService"]
        VS["ReviewService"]
    end
    C[("Catalogue<br/>TestDatabaseConnection<br/>MySQL")]
    R[("Location<br/>RentalDatabase<br/>MySQL")]
    M[("Avis<br/>ReviewsDb<br/>MongoDB")]
    MC --> C
    MC --> RS
    MC --> VS
    CC --> R
    RC --> VS
    RC --> C
    RC --> R
    RS --> C
    RS --> R
    VS --> M
```

```mermaid
erDiagram
    GENRE ||--o{ MOVIE : contient
    MEMBERSHIPTYPE ||--o{ CUSTOMER : definit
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
    MEMBERSHIPTYPE {
        int Id PK
        string Name
        int DiscountPercent
    }
    CUSTOMER {
        int Id PK
        string Name
        string Email
        int MembershipTypeId FK
    }
    RENTAL {
        int Id PK
        int MovieId
        int CustomerId FK
        datetime RentedAt
    }
```

`Rental.MovieId`, `Review.MovieId` et `Review.CustomerId` sont des **références logiques** : le film, le client et l'avis ne sont pas dans la même base, et une clé étrangère ne peut pas traverser deux bases.

```text
Controllers/   Genre, Movie, Customer, Review, Home
Models/        Movie, Genre, Customer, MembershipType, Rental, Review, ReviewInput,
               MovieDetailsViewModel, CustomerListItemViewModel, MovieCustomerViewModel,
               ApplicationDbContext (catalogue), RentalDbContext (location)
Services/      RentalService (location sur deux bases), ReviewService (MongoDB)
Data/Seed/     genres.json
Migrations/    Catalog/   Rental/
Views/         Genre, Movie, Customer
Program.cs     Deux DbContext, MongoDB, services
```

## Réalisation par partie

<details>
<summary><b>1. Finalisation des bases de données</b></summary>

`Customer` appartenait au catalogue dans le TP2. Il passe dans le contexte de location :

1. Le `DbSet` des clients est retiré de `ApplicationdbContext`, qui ne garde que `movies` et `genres`.
2. Migration du catalogue : `CatalogV2` supprime la table `customers` de la base du catalogue.
3. `RentalDbContext` reçoit `MembershipType` (type d'abonnement) et un `Customer` enrichi (`Email`, `MembershipTypeId`, navigation `MembershipType`, collection `Rentals`).
4. Migration de la location : `RentalV2`.

```powershell
dotnet ef migrations add CatalogV2 --context ApplicationdbContext --output-dir Migrations/Catalog
dotnet ef database update --context ApplicationdbContext
dotnet ef migrations add RentalV2 --context RentalDbContext --output-dir Migrations/Rental
dotnet ef database update --context RentalDbContext
```

Dès qu'il y a deux contextes, l'option `--context` est **obligatoire** : sans elle, l'outil répond « More than one DbContext was found ». Chaque constructeur doit prendre `DbContextOptions<SonContexte>` (version générique).

```csharp
public class Customer
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [EmailAddress]
    public string? Email { get; set; }

    public int MembershipTypeId { get; set; }
    public MembershipType? MembershipType { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
```

</details>

<details>
<summary><b>2. Clients : affichage et formulaire d'ajout</b></summary>

**Deux façons d'afficher la liste**, avec le SQL écrit dans la console (`ToQueryString()`) :

```csharp
// Méthode 1 : Include (toutes les colonnes des deux tables, entités complètes)
var query = _db.Customers
    .AsNoTracking()
    .Include(c => c.MembershipType)
    .OrderBy(c => c.Name);
Console.WriteLine(query.ToQueryString());

// Méthode 2 : Select vers un ViewModel (uniquement les colonnes utiles)
var light = _db.Customers
    .AsNoTracking()
    .OrderBy(c => c.Name)
    .Select(c => new CustomerListItemViewModel
    {
        Name = c.Name,
        Email = c.Email,
        MembershipName = c.MembershipType!.Name,
        DiscountPercent = c.MembershipType!.DiscountPercent
    });
```

SQL équivalent généré par EF Core (forme simplifiée) :

```sql
-- Include : toutes les colonnes des deux tables
SELECT c.Id, c.Email, c.MembershipTypeId, c.Name, m.Id, m.DiscountPercent, m.Name
FROM Customers AS c INNER JOIN MembershipTypes AS m ON c.MembershipTypeId = m.Id
ORDER BY c.Name;

-- Select : seulement 4 colonnes
SELECT c.Name, c.Email, m.Name, m.DiscountPercent
FROM Customers AS c INNER JOIN MembershipTypes AS m ON c.MembershipTypeId = m.Id
ORDER BY c.Name;
```

**Ce que l'on remarque :** les deux requêtes font la même jointure, mais `Select` ne transfère que les colonnes affichées. Le résultat est un ViewModel et non des entités, ce qui convient à un affichage en lecture seule.

**Effet de `AsNoTracking()` :** EF Core ne conserve pas les entités dans son suivi des changements. La lecture est plus rapide et consomme moins de mémoire. En contrepartie, modifier ces objets puis appeler `SaveChanges` n'enregistre rien.

**Formulaire d'ajout.** La liste déroulante des abonnements est remplie par `LoadMemberships()`, et le POST est protégé par `[ValidateAntiForgeryToken]`. Quand `ModelState` est invalide, les messages sont extraits puis affichés dans la vue :

```csharp
ViewBag.Errors = ModelState.Values
    .SelectMany(v => v.Errors)      // aplatit les erreurs de tous les champs
    .Select(e => e.ErrorMessage)    // ne garde que les messages
    .ToList();
```

`ModelState` collecte à la fois les erreurs de **liaison** (texte saisi dans un champ numérique) et de **validation** (`[Required]`, `[EmailAddress]`). Avec un nom vide, la vue affiche « The Name field is required. » au-dessus du formulaire.

</details>

<details>
<summary><b>3. Seed data</b></summary>

Règles respectées :

| Règle de `HasData` | Application dans le projet |
|---|---|
| Clés primaires **explicites**, même pour un `int` auto-incrémenté | `Id = 1`, `2`, `3` sur les films, abonnements et clients. C'est ainsi qu'EF sait quelle ligne mettre à jour ou supprimer à la migration suivante. |
| Données **figées dans la migration** | Modifier le seed puis refaire `migrations add` génère un `UpdateData` ou un `DeleteData`. |
| Seulement les **clés étrangères**, jamais les navigations | `GenreId` et `MembershipTypeId` sont renseignés, pas `Genre` ni `MembershipType`. |
| Identifiants **stables** | Les Guid des genres sont écrits en dur dans `genres.json` : un `Guid.NewGuid()` changerait à chaque exécution et corromprait le modèle. |
| **Chaque contexte sème ses propres tables** | Le catalogue sème genres et films, la location sème abonnements et clients. |

Les genres viennent d'un fichier JSON, copié dans `bin/` par le `.csproj` (sans cela, la lecture échoue) :

```xml
<ItemGroup>
  <None Update="Data\Seed\genres.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

```csharp
// ApplicationdbContext.OnModelCreating
modelBuilder.Entity<Movie>()
    .HasOne(m => m.Genre).WithMany(g => g.Movies).HasForeignKey(m => m.GenreId);

var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
var genreList = JsonSerializer.Deserialize<List<Genre>>(File.ReadAllText(path),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<Genre>();
modelBuilder.Entity<Genre>().HasData(genreList);

modelBuilder.Entity<Movie>().HasData(
    new Movie { Id = 1, Name = "Inception",    GenreId = scienceFiction, IsAvailable = true },
    new Movie { Id = 2, Name = "Gladiator",    GenreId = action,         IsAvailable = true },
    new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
```

```csharp
// RentalDbContext.OnModelCreating
modelBuilder.Entity<MembershipType>().HasData(
    new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
    new MembershipType { Id = 2, Name = "Premium",  DiscountPercent = 10 },
    new MembershipType { Id = 3, Name = "Gold",     DiscountPercent = 20 });

modelBuilder.Entity<Customer>().HasData(
    new Customer { Id = 1, Name = "Amal Ben Salah",   Email = "amal@example.com",    MembershipTypeId = 2 },
    new Customer { Id = 2, Name = "Youssef Trabelsi", Email = "youssef@example.com", MembershipTypeId = 1 });
```

```powershell
dotnet ef migrations add SeedCatalog --context ApplicationdbContext --output-dir Migrations/Catalog
dotnet ef migrations add SeedRental  --context RentalDbContext      --output-dir Migrations/Rental
```

</details>

<details>
<summary><b>4.1 Ajout d'un film</b></summary>

| Contrainte du sujet | Réalisation |
|---|---|
| Liste déroulante des genres | `LoadGenres()` remplit `ViewBag.GenreId` (`SelectList`), la vue lit `asp-items="ViewBag.GenreId"`. |
| Validation en français | `[Required]` et `[StringLength(100, MinimumLength = 2)]` sur `Movie.Name`, avec `ErrorMessage` en français. |
| `IsAvailable = true` à la création, non saisi | `[Bind("Name,GenreId")]` exclut `IsAvailable`, et le contrôleur le force à `true`. |
| Anti-falsification et redirection | `[ValidateAntiForgeryToken]` puis `RedirectToAction(nameof(Index))`. |
| Nom du genre, pas son Guid | `Include(m => m.Genre)` dans `Index`. |

```csharp
public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
    public string? Name { get; set; } = string.Empty;

    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    [ConcurrencyCheck]
    public bool IsAvailable { get; set; } = true;
}
```

Dans `Edit`, l'entité est rechargée et seuls `Name` et `GenreId` sont modifiés : avec `_db.Update(movie)`, `IsAvailable` (non posté, donc `true`) aurait écrasé l'état réel d'un film déjà loué.

</details>

<details>
<summary><b>4.2 Location d'un film sur deux bases</b></summary>

Louer un film modifie **deux bases** : `Movie.IsAvailable` (catalogue) et une ligne `Rental` (location). Une transaction ne couvre qu'une seule base : l'opération n'est donc pas atomique, et il faut gérer les échecs soi-même.

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant C as MovieController
    participant S as RentalService
    participant K as Catalogue
    participant L as Location
    U->>C: POST /Movie/Rent (id, customerId)
    C->>S: RentMovieAsync
    S->>L: Le client existe ?
    S->>K: Le film existe ?
    S->>K: UPDATE IsAvailable a 0 WHERE Id et IsAvailable a 1
    alt 0 ligne modifiee
        S-->>C: Echec, film plus disponible
    else reservation reussie
        S->>L: INSERT Rental
        alt insertion en echec
            S->>K: Compensation, IsAvailable a 1
            S-->>C: Echec, film remis a disposition
        else succes
            S-->>C: Succes
        end
    end
    C-->>U: Redirection vers Details avec message
```

```csharp
// 1. Réservation atomique : le test et l'écriture sont une seule requête
var reserved = await _catalog.movies!
    .Where(m => m.Id == movieId && m.IsAvailable)
    .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));

if (reserved == 0)
    return new RentalResult(false, "Ce film n'est plus disponible.");

// 2. Création de la location dans l'autre base
try
{
    _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
    await _rental.SaveChangesAsync();
    return new RentalResult(true);
}
catch (Exception ex)
{
    // 3. Compensation : on remet le film à disposition
    await _catalog.movies!
        .Where(m => m.Id == movieId)
        .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
    return new RentalResult(false, "La location a échoué. Le film a été remis à disposition, réessayez.");
}
```

| Mécanisme | Rôle |
|---|---|
| Concurrence optimiste | Aucun verrou : le `AND IsAvailable = 1` fait du test et de l'écriture une seule requête. Si deux clients louent en même temps, un seul obtient une ligne modifiée, l'autre reçoit « n'est plus disponible ». |
| `[ConcurrencyCheck]` | Protège aussi `SaveChanges` (par exemple `Edit` pendant une location) par un `DbUpdateConcurrencyException`. Le `RowVersion` du sujet est propre à SQL Server et n'est pas utilisé ici. |
| Compensation | Annule la première écriture quand la seconde échoue. Si la compensation échoue aussi, l'erreur est journalisée en `LogCritical`. |

Côté interface, l'action `Rent` (POST, `[ValidateAntiForgeryToken]`) appelle le service et place le message dans `TempData`. La vue `Details` n'affiche le bouton « Louer » que si `IsAvailable` est vrai, et montre le message d'erreur du service en cas d'échec.

</details>

<details>
<summary><b>5. MongoDB : avis des clients</b></summary>

Les avis ont une structure variable (note, commentaire, étiquettes, mention de spoiler...), sont surtout lus et n'ont pas de relations fortes. Ils vont dans MongoDB, le catalogue reste en SQL.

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

**Les trois opérations demandées** (`ReviewService`) :

```csharp
// Tous les avis d'un film
_reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

// Insertion d'un avis
_reviews.InsertOneAsync(review);

// Moyenne : pipeline d'agrégation exécuté par MongoDB
_reviews.Aggregate()
    .Match(r => r.MovieId == movieId)
    .Group(r => r.MovieId, g => new { Avg = g.Average(x => x.Rating), Count = g.Count() })
    .FirstOrDefaultAsync();
```

**`MovieController.Details`** charge le film dans MySQL, puis les avis et la note moyenne dans MongoDB, et transmet le tout à la vue par un seul ViewModel :

```csharp
var (average, count) = await _reviewService.GetStatsAsync(id);
var vm = new MovieDetailsViewModel
{
    Movie = movie,                                          // MySQL
    Customers = await _rentalService.GetCustomerOptionsAsync(),
    Reviews = await _reviewService.GetByMovieAsync(id),     // MongoDB
    AverageRating = average,
    ReviewCount = count
};
```

Le formulaire « Donner un avis » poste un `ReviewInput`, volontairement séparé de `Review` : l'utilisateur ne peut pas envoyer l'`Id` ni la date. `ReviewController.Create` vérifie à la main que le film et le client existent (MongoDB n'a pas de clé étrangère), range les étiquettes dans une liste, et ajoute `spoiler` dans `Extra` uniquement si la case est cochée.

**Comparaison SQL et MongoDB :**

| Aspect | SQL (EF Core, MySQL) | MongoDB |
|---|---|---|
| Schéma | Fixe, évolue par migrations | Flexible, collection créée à la première insertion |
| Relations | Clés étrangères, `Include` | Références logiques, cohérence à la charge du code |
| Transactions | ACID sur plusieurs tables | Atomique sur **un document** ; multi-documents avec replica set. Aucune transaction ne couvre MySQL et MongoDB |
| Outils de migration | `dotnet ef`, historique dans la base | Aucun équivalent intégré (champ de version, scripts) |
| Accès aux données | `DbContext`, LINQ, suivi des changements | Driver natif, sans suivi des changements |
| Calcul d'une moyenne | `AVG` dans la requête SQL | Pipeline d'agrégation (`Match` puis `Group`) |

</details>

## Parcours de démonstration

Scénario d'environ cinq minutes, à partir d'une base fraîchement créée (voir [Démarrage rapide](#démarrage-rapide)). Chaque étape indique le résultat attendu.

<details>
<summary><b>Étape 1 : clients, deux requêtes SQL et validation</b></summary>

1. Ouvrir `/Customer` : **Amal Ben Salah** (Premium, 10 %) et **Youssef Trabelsi** (Standard, 0 %). Le terminal affiche le SQL de la méthode `Include`.
2. Ouvrir `/Customer/Light` : même liste, mais le SQL affiché ne contient que quatre colonnes.
3. Ouvrir `/Customer/Create` et valider avec un nom vide : la liste d'erreurs apparaît au-dessus du formulaire. Avec un nom et un abonnement valides, le client est créé et la liste le contient.

</details>

<details>
<summary><b>Étape 2 : création d'un film et validation</b></summary>

1. `/Movie` : les trois films du seed avec le **nom** de leur genre.
2. `/Movie/Create` avec un nom d'une seule lettre : « Le nom doit contenir entre 2 et 100 caractères. », rien n'est enregistré.
3. Avec un nom valide et un genre : redirection vers la liste, le film est disponible.

</details>

<details>
<summary><b>Étape 3 : location sur deux bases, concurrence et refus</b></summary>

1. Ouvrir `/Movie/Details/1` dans **deux onglets**. Les deux affichent « Disponible » et le bouton « Louer ».
2. Dans le premier onglet, choisir Amal et cliquer sur « Louer » : message vert, le film passe à « Loué » et le bouton disparaît.
3. Dans la base du catalogue, `movies.IsAvailable` vaut `0` pour ce film. Dans la base de location, `rentals` contient une ligne avec le bon `MovieId`, le bon `CustomerId` et `RentedAt`.
4. Dans le second onglet (qui montre encore le bouton), cliquer sur « Louer » : message rouge **« Ce film n'est plus disponible. »**, et `rentals` ne contient toujours qu'une seule ligne.

</details>

<details>
<summary><b>Étape 4 : avis MongoDB et moyenne</b></summary>

1. Sur `/Movie/Details/1`, publier un avis : note 4, commentaire, étiquettes `culte, twist`, case spoiler cochée.
2. L'avis apparaît avec le nom du client, ses étiquettes et le badge « spoiler ». La note moyenne affiche `4,0 / 5 (1 avis)`.
3. Publier un second avis avec la note 2, sans spoiler : la moyenne passe à `3,0 / 5 (2 avis)`.
4. `/Review/Average/1` renvoie la moyenne et le nombre d'avis en JSON, et `/Review/ByMovie/1` renvoie les avis : seul le premier contient `spoiler` (sous `extra`), preuve du schéma flexible.

</details>

<details>
<summary><b>Étape 5 : preuve de l'absence de lien entre les bases</b></summary>

1. Créer un film de test, lui donner un avis, puis le supprimer depuis la liste.
2. L'avis est toujours présent dans MongoDB (`/Review/ByMovie/<id>`) : aucune clé étrangère ne relie les deux bases, et la cohérence est à la charge du code.

</details>

## Routes

| URL | Rôle |
|---|---|
| `/Genre`, `/Genre/Create` | Liste et création des genres |
| `/Movie` | Liste des films, tri `?sortOrder=name`, pagination `?page=2&pageSize=5` |
| `/Movie/Create`, `/Movie/Edit/{id}`, `/Movie/Delete/{id}` | CRUD des films |
| `/Movie/Details/{id}` | Film, disponibilité, location, avis et note moyenne |
| `/Movie/Rent` (POST) | Location, via `RentalService` |
| `/Customer`, `/Customer/Light`, `/Customer/Create` | Clients : `Include`, `Select`, ajout |
| `/Review/ByMovie/{movieId}` | Avis d'un film (JSON) |
| `/Review/Average/{movieId}` | Moyenne et nombre d'avis (JSON) |
| `/Review/Create` (POST) | Insertion d'un avis |
| `/Movie/released/{année}/{mois?}` | Route du TP1 (attribute routing) |

## Décisions de conception

| Décision | Raison |
|---|---|
| Un contexte par domaine (catalogue, location) | Chaque domaine a sa base et son historique de migrations, ce qui sépare les responsabilités. |
| `Rental.MovieId` sans navigation ni clé étrangère | Le film est dans une autre base : une clé étrangère ne peut pas traverser deux bases. |
| `DeleteBehavior.Restrict` entre `Customer` et `MembershipType` | Supprimer un abonnement ne doit pas supprimer silencieusement ses clients. |
| Relation `Genre`-`Movie` laissée en `Cascade` (comportement par défaut) | Un film sans genre n'a pas de sens ici ; passer à `Restrict` serait la variante prudente. |
| Réservation par `ExecuteUpdateAsync ... WHERE IsAvailable` | La concurrence est réglée par la base, sans verrou ni lecture préalable. |
| `ReviewInput` séparé de `Review` | Protection contre le sur-postage : `Id` et date ne sont jamais acceptés depuis le formulaire. |
| Avis dans MongoDB | Structure variable, surtout des lectures, pas de relations fortes. |
| MySQL avec Pomelo à la place de SQL Server | LocalDB n'était pas disponible. `HasDefaultSchema` et `RowVersion`, propres à SQL Server, ne sont pas repris. |

## Difficultés rencontrées

| Problème | Cause et solution |
|---|---|
| Colonne `GenreId1` en trop dans la migration | `Movie.GenreId` était un `int` alors que `Genre.Id` est un `Guid` : la clé étrangère doit avoir le même type que la clé référencée. |
| `DbContextOptions` introuvable ou erreur de constructeur | Avec plusieurs contextes, le constructeur doit prendre `DbContextOptions<SonContexte>`. |
| « More than one DbContext was found » | Ajouter `--context` à chaque commande `dotnet ef`. |
| `ServerVersion` ambigu (CS0104) | Le type existe dans `MongoDB.Driver` et dans EF Core : utiliser `Microsoft.EntityFrameworkCore.ServerVersion`. |
| `@page` en erreur dans Razor (RZ3906) | `page` est une directive réservée : variable renommée `currentPage`. |
| Pagination bloquée sur la page 1 | La vue lisait la mauvaise clé de `ViewData` (`CurrentPage` au lieu de `Page`). |
| LocalDB introuvable (erreur 52) | Passage à MySQL avec Pomelo. |
| Le scaffolding réclame SQL Server | Package installé temporairement le temps de la génération, puis retiré. |
| Pomelo 9 en conflit avec EF Core 10 | Les packages EF Core sont fixés en `9.0.*`. |
| `RentalService` introuvable à la compilation | Le dossier `Services` était incomplet : les deux classes doivent exister avec `namespace TP2.Services`. |

## Limites et pistes d'amélioration

- **Compensation non garantie.** Si la compensation échoue aussi (base du catalogue indisponible), le film reste bloqué : seul un `LogCritical` le signale. Un pattern **outbox** ou une **saga** serait la solution robuste.
- **`Details` dépend de MongoDB.** Si MongoDB est arrêté, la page échoue. Il faudrait intercepter l'exception et afficher le film sans les avis.
- **Pas d'index MongoDB** sur `MovieId`. Il serait utile avec beaucoup d'avis.
- **Avis orphelins.** Supprimer un film ne supprime pas ses avis ; un nettoyage périodique ou un événement de suppression serait nécessaire.
- **Pas de tests automatisés.** La validation est faite à la main (voir le parcours de démonstration et la checklist).

## Questions probables et réponses

<details>
<summary><b>Pourquoi la location n'est-elle pas atomique ?</b></summary>

Une transaction ne couvre qu'une seule base de données. Ici deux bases sont modifiées : si la première écriture réussit et que la seconde échoue, elles deviennent incohérentes. On écrit donc d'abord dans le catalogue (avec contrôle de concurrence), puis dans la location, et on **compense** la première écriture si la seconde échoue.

</details>

<details>
<summary><b>Comment évite-t-on que deux clients louent le même film ?</b></summary>

Par la concurrence optimiste : l'`UPDATE` ne s'applique que si `IsAvailable` vaut encore `1`. Le test et l'écriture forment une seule requête, donc un seul client obtient une ligne modifiée. L'autre reçoit « Ce film n'est plus disponible », sans verrou.

</details>

<details>
<summary><b>Pourquoi `HasData` exige-t-il des clés explicites ?</b></summary>

EF Core compare le seed du modèle à celui de la migration précédente. Sans clé explicite, il ne saurait pas quelle ligne mettre à jour ou supprimer : il génère un `InsertData`, `UpdateData` ou `DeleteData` selon la clé.

</details>

<details>
<summary><b>Pourquoi pas de clé étrangère entre `Rental` et `Movie` ?</b></summary>

Les deux tables sont dans deux bases différentes, et une contrainte de clé étrangère ne peut pas traverser deux bases. `MovieId` est une référence logique, vérifiée dans le code.

</details>

<details>
<summary><b>Quelle différence entre `Include` et `Select` ?</b></summary>

`Include` charge les entités liées complètes (toutes les colonnes des deux tables). `Select` vers un ViewModel ne charge que les colonnes utiles. Dans les deux cas la jointure existe, mais `Select` transfère moins de données.

</details>

<details>
<summary><b>À quoi sert `AsNoTracking()` ?</b></summary>

À désactiver le suivi des changements pour les lectures seules : c'est plus rapide et moins coûteux en mémoire. Une modification faite ensuite sur ces objets ne serait pas enregistrée par `SaveChanges`.

</details>

<details>
<summary><b>`[ValidateAntiForgeryToken]` protège de quoi ?</b></summary>

Du **CSRF** (requête forgée depuis un autre site). Le jeton est inséré par le tag helper `<form asp-action>`. Le XSS est géré par l'encodage automatique de Razor, pas par cet attribut, contrairement à ce que dit l'énoncé du TP2.

</details>

<details>
<summary><b>Pourquoi MongoDB pour les avis et pas SQL ?</b></summary>

Leur structure varie (étiquettes, spoiler, plateforme...), ils sont surtout lus et n'ont pas de relations fortes : un schéma flexible évite des migrations à chaque nouveau champ. Le catalogue, structuré et relationnel, reste en SQL.

</details>

<details>
<summary><b>Où est calculée la moyenne des notes ?</b></summary>

Dans MongoDB, par un pipeline d'agrégation (`Match` puis `Group` avec `Average`). Un seul résultat est renvoyé, sans rapatrier tous les avis dans l'application.

</details>

## Checklist de validation

- [ ] `dotnet build` : 0 erreur
- [ ] Les deux bases MySQL existent, chacune avec son propre `__efmigrationshistory`
- [ ] La base du catalogue n'a plus de table `customers`
- [ ] `membershiptypes` contient Standard (0 %), Premium (10 %) et Gold (20 %), et `customers` contient deux clients
- [ ] `movies` contient trois films du seed, avec `GenreId` et `IsAvailable`
- [ ] `rentals` n'a pas de clé étrangère vers `movies`, seulement vers `customers`
- [ ] `/Customer` et `/Customer/Light` affichent les clients, avec deux requêtes SQL différentes dans le terminal
- [ ] `/Customer/Create` avec un nom vide affiche la liste d'erreurs
- [ ] `/Movie/Create` avec un nom d'une lettre affiche le message en français
- [ ] Louer un film : `IsAvailable` passe à 0 et une ligne apparaît dans `rentals`
- [ ] Une seconde location du même film est refusée (« n'est plus disponible ») sans créer de deuxième ligne
- [ ] Un avis publié apparaît avec ses étiquettes, et la note moyenne est recalculée
- [ ] Seul l'avis avec spoiler contient le champ `spoiler`
- [ ] `/Review/Average/{id}` et `/Review/ByMovie/{id}` renvoient du JSON cohérent

## Auteur

**Haddar Souhayl** : GL3/2, TP2 et TP3.
