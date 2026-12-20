# TP4 : Architecture en couches, Repository générique et Identity

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-9.0-512BD4)
![MySQL](https://img.shields.io/badge/MySQL%20%2F%20MariaDB-Pomelo-4479A1?logo=mysql&logoColor=white)
![MongoDB](https://img.shields.io/badge/MongoDB-Driver%203.x-47A248?logo=mongodb&logoColor=white)
![Identity](https://img.shields.io/badge/ASP.NET%20Core-Identity-5C2D91)

Application ASP.NET Core MVC de location de films, construite en trois étapes (TP2, TP3, TP4). Ce TP4 apporte deux choses : une **architecture en couches** (Controller → Service → Repository → DbContext) avec un Repository générique et des requêtes LINQ, puis la **sécurité** avec ASP.NET Core Identity (utilisateurs, rôles, autorisation).

Fil conducteur : *« Un utilisateur connecté loue un film disponible ; l'administrateur gère le catalogue. »*

> **Comment lire ce document.** Les titres de la section [Réalisation par partie](#réalisation-par-partie) se déplient : chaque question (Q1 à Q11) y a sa réponse, son code et sa justification. Le [Scénario de validation](#scénario-de-validation-partie-iii) renvoie aux captures du dossier [`Screenshots/`](Screenshots/), et la [Checklist](#checklist-de-validation) permet de tout vérifier.

## Sommaire

1. [Ce que montre ce projet](#ce-que-montre-ce-projet)
2. [Prérequis](#prérequis)
3. [Démarrage rapide](#démarrage-rapide)
4. [Architecture](#architecture)
5. [Réalisation par partie](#réalisation-par-partie)
6. [Scénario de validation (partie III)](#scénario-de-validation-partie-iii)
7. [Routes et autorisations](#routes-et-autorisations)
8. [Décisions de conception](#décisions-de-conception)
9. [Difficultés rencontrées](#difficultés-rencontrées)
10. [Limites connues](#limites-connues)
11. [Questions probables et réponses](#questions-probables-et-réponses)
12. [Checklist de validation](#checklist-de-validation)
13. [Auteur](#auteur)

## Ce que montre ce projet

| Objectif du sujet | Où le voir |
|---|---|
| Repository générique, un contexte par entité (Q1) | `Repositories/GenericRepository.cs`, `RepositoryRegistration.cs` |
| Unit of Work (Q2) | `Repositories/UnitOfWork.cs` |
| Repository MongoDB sans héritage du générique (Q3) | `Repositories/IReviewRepository.cs` |
| Requêtes LINQ en syntaxe méthode, dans les services | `Services/MovieService.cs`, `RentalService.cs`, `GenreService.cs` |
| Service qui traverse deux contextes, sans N+1 (Q4) | `RentalService.GetRentalHistoryAsync` |
| Durées de vie, captive dependency (Q5) | `Program.cs` (tous les services en *scoped*) |
| Identity dans un contexte dédié (Q6) | `Data/AppIdentityDbContext.cs`, `Migrations/Identity/` |
| Ordre des middlewares (Q7) | `Program.cs` (`UseAuthentication` avant `UseAuthorization`) |
| Inscription liée au client, deux bases (Q8) | `Services/UserCustomerService.cs` |
| Rôles, compte admin, User Secrets | `Data/IdentitySeeder.cs` |
| Autorisation, 302 Login contre 302 AccessDenied (Q9) | Attributs des contrôleurs |
| Location concurrente (Q10) | `MovieRepository.TryReserveAsync`, `[ConcurrencyCheck]` |
| IDOR sur le détail d'une location (Q11) | `RentalController.Details`, `RentalService.GetRentalDetailsAsync` |

## Prérequis

| Outil | Version utilisée | Remarque |
|---|---|---|
| SDK .NET | 10 | `dotnet --version` |
| `dotnet-ef` | compatible EF Core 9 | `dotnet tool install --global dotnet-ef` |
| MySQL / MariaDB | XAMPP, port 3307 sur ma machine | Pomelo (`UseMySql`) à la place de SQL Server, le code EF Core reste le même. |
| MongoDB Community Server | 9.x | Service local, port 27017. |

Packages : EF Core, Design et Tools en **9.0.\***, `Pomelo.EntityFrameworkCore.MySql` 9.0.0, `MongoDB.Driver` 3.x, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` et `Identity.UI` en **9.0.\***. Les packages Identity restent en 9.0 : la version 10 exige EF Core 10 et casserait la compatibilité avec Pomelo 9 (erreur NU1605).

> L'espace de noms racine reste `TP2` (nom du projet `TP2.csproj`, hérité du TP2), même si le dossier s'appelle TP 4.

## Démarrage rapide

```powershell
git clone -b TP4 https://github.com/SouhaylL/TP-Framework-Developpement.git
cd TP-Framework-Developpement
```

**1. Créer les trois bases vides dans phpMyAdmin.** Le démarrage de l'application ouvre une connexion à chaque base (détection de version MySQL), donc elles doivent exister avant `dotnet run` ou `dotnet ef` :

```sql
CREATE DATABASE TestDatabaseConnection CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE DATABASE RentalDatabase         CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE DATABASE IdentityDatabase       CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

**2. Adapter `appsettings.json`** (port et mot de passe MySQL). Il ne contient **aucun secret** :

```json
"ConnectionStrings": {
  "DefaultConnection":  "Server=localhost;Port=3307;Database=TestDatabaseConnection;User=root;Password=",
  "DefaultConnection2": "Server=localhost;Port=3307;Database=RentalDatabase;User=root;Password=",
  "IdentityConnection": "Server=localhost;Port=3307;Database=IdentityDatabase;User=root;Password="
},
"MongoDb": { "ConnectionString": "mongodb://127.0.0.1:27017", "DatabaseName": "ReviewsDb" },
"SeedAdmin": { "Email": "admin@cinema.local" }
```

**3. Définir le mot de passe de l'administrateur dans User Secrets** (jamais dans un fichier versionné) :

```powershell
dotnet user-secrets set "SeedAdmin:Password" "<votre mot de passe : 8+ caractères, chiffre, majuscule, minuscule>"
```

**4. Appliquer les migrations** (trois contextes, donc `--context` obligatoire). Le seed des genres, films, abonnements et clients est dans les migrations :

```powershell
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext
```

**5. Lancer** (MySQL et MongoDB démarrés) :

```powershell
dotnet run
```

Ouvrir `http://localhost:5128`. Au démarrage, `IdentitySeeder` crée les rôles `Admin` et `Customer`, puis le compte `admin@cinema.local` avec le mot de passe lu dans User Secrets. Les inscriptions suivantes passent par `/Identity/Account/Register`.

## Architecture

```mermaid
flowchart LR
    C["Controllers"] --> S["Services"]
    S --> R["Repositories<br/>+ Unit of Work"]
    R --> D1[("CatalogDbContext<br/>TestDatabaseConnection")]
    R --> D2[("RentalDbContext<br/>RentalDatabase")]
    R --> D3[("MongoDB<br/>ReviewsDb")]
    C -.-> U["UserManager / SignInManager"]
    U --> D4[("AppIdentityDbContext<br/>IdentityDatabase")]
```

Règle de dépendance : **un contrôleur ou un service ne référence jamais un `DbContext`**. Preuve (aucun résultat attendu) :

```powershell
Select-String -Path "Controllers\*.cs", "Services\*.cs" -Pattern "DbContext"
```

Seules exceptions voulues : `UserManager` et `SignInManager` (Identity) dans les contrôleurs d'authentification.

```mermaid
erDiagram
    GENRE ||--o{ MOVIE : contient
    MEMBERSHIPTYPE ||--o{ CUSTOMER : definit
    CUSTOMER ||--o{ RENTAL : effectue
    GENRE { guid Id PK  string Name }
    MOVIE { int Id PK  string Name  guid GenreId FK  bool IsAvailable }
    MEMBERSHIPTYPE { int Id PK  string Name  int DiscountPercent }
    CUSTOMER { int Id PK  string Name  string Email  int MembershipTypeId FK }
    RENTAL { int Id PK  int MovieId  int CustomerId FK  datetime RentedAt }
    APPLICATIONUSER { string Id PK  string Email  string City  int CustomerId }
```

`Rental.MovieId`, `Review.MovieId` et `ApplicationUser.CustomerId` sont des **références logiques** : les deux côtés sont dans des bases différentes, et une clé étrangère ne traverse pas deux bases.

```text
Controllers/   Genre, Movie, Customer, Review, Rental, UserManagement, Home
Data/          CatalogDbContext, RentalDbContext, AppIdentityDbContext, IdentitySeeder
Models/        Movie, Genre, Customer, MembershipType, Rental, Review, ApplicationUser
ViewModels/    PagedResult, QueryViewModels, MovieDetailsViewModel, ReviewInput, RentalDetailsVm...
Repositories/  GenericRepository, MovieRepository, ReviewRepository, UnitOfWork, RepositoryRegistration
Services/      MovieService, GenreService, CustomerService, ReviewService, RentalService, UserCustomerService
Areas/Identity/Pages/Account/   Register, Login, Logout (scaffoldées, ApplicationUser)
Migrations/    Catalog/ (CatalogV2, SeedCatalog, MovieValidation)
               Rental/ (InitialRental, RentalV2, SeedRental)
               Identity/ (InitialIdentity)
               et à la racine de Migrations/ : InitialCreate, AddGenreMovieRelation, AddIsAvailable
               (migrations du catalogue créées au TP2, avant l'introduction des sous-dossiers)
Screenshots/   Captures de la partie III
```

## Réalisation par partie

### Partie I : architecture en couches

<details>
<summary><b>I.1 et I.2, Q1 : Repository générique et deux contextes</b></summary>

`GenericRepository<T>` demande un `DbContext` (classe de base) à son constructeur. Or `AddDbContext<CatalogDbContext>` et `AddDbContext<RentalDbContext>` n'enregistrent que les **types concrets** : aucun service de type `DbContext` n'existe, d'où l'`InvalidOperationException` au premier accès. Enregistrer un seul contexte ne règle rien : `IGenericRepository<Customer>` recevrait `CatalogDbContext`, dont le modèle ne contient pas `Customer`.

Solution retenue : une **fabrique entité → contexte**.

```csharp
public static IServiceCollection AddRepository<TEntity, TContext>(this IServiceCollection services)
    where TEntity : class where TContext : DbContext
    => services.AddScoped<IGenericRepository<TEntity>>(sp =>
        new GenericRepository<TEntity>(sp.GetRequiredService<TContext>()));

builder.Services
    .AddRepository<Genre, CatalogDbContext>()
    .AddRepository<Customer, RentalDbContext>()
    .AddRepository<Rental, RentalDbContext>()
    .AddRepository<MembershipType, RentalDbContext>();
```

| Option | Avantages | Inconvénients |
|---|---|---|
| **Fabrique entité → contexte (retenue)** | Les services gardent `IGenericRepository<Movie>`, une seule implémentation, règle de dépendance respectée | Une ligne par entité ; une entité ne peut pas être dans deux contextes |
| Paramètre de type `TContext` | Une seule implémentation | Le type du contexte remonte dans les services (viole la règle) |
| Repositories par contexte | Très explicite | Beaucoup de code répété |

</details>

<details>
<summary><b>Q2 : où appeler <code>SaveChangesAsync</code> ?</b></summary>

Dans une **classe dédiée (Unit of Work)**, appelée par le service à la fin du cas d'usage, jamais dans le repository : un cas d'usage touchant plusieurs entités s'arrêterait sinon à moitié. Les repositories d'une même requête partagent le même contexte (*scoped*), donc un seul `SaveChangesAsync` valide tout dans une transaction. Il y a un Unit of Work **par contexte** (`ICatalogUnitOfWork`, `IRentalUnitOfWork`) : aucune transaction ne couvre les deux bases.

</details>

<details>
<summary><b>I.3, Q3 : repositories spécifiques et MongoDB</b></summary>

`IMovieRepository` hérite du générique et ajoute `GetByGenreAsync`, `GetAvailableAsync` (avec `Include`), puis `TryReserveAsync` et `ReleaseAsync` (location, voir Q10).

`IReviewRepository` **n'hérite pas** de `IGenericRepository<T>` : MongoDB n'a pas de suivi des changements (`Update` et `Remove` du contrat marquent l'entité, alors que `InsertOne` ou `DeleteOne` s'exécutent immédiatement), pas d'unité de travail, une clé `ObjectId` et un fournisseur LINQ différent. Hériter forcerait des `NotSupportedException` (violation de Liskov) et exposerait des méthodes inutilisables (ségrégation des interfaces).

</details>

<details>
<summary><b>I.4 et I.5 : les douze requêtes LINQ</b></summary>

Toute requête portant une règle métier est écrite **dans le service**, en syntaxe méthode, sur `IQueryable<T> Query()` fourni par le repository.

| N° | Méthode | Opérateurs | Point clé |
|---|---|---|---|
| 1 | `GetMoviesByGenreNameAsync` | Include, Where, OrderBy | filtre sur le nom du genre |
| 2 | `GetAllOrderedAsync` | OrderBy, ThenBy | tri nom puis genre |
| 3 | `GetByGenreIdAsync` | Where | délégué au repository |
| 4 | `GetAvailableByGenrePagedAsync` | Where, OrderBy, ThenBy, Skip, Take | `LIMIT 3 OFFSET 3`, deux requêtes (`COUNT(*)` + page) |
| 5 | `GetMovieListAsync` | Select | 3 colonnes, l'entité n'est jamais exposée |
| 6 | `GetMovieCountByGenreAsync` | GroupBy, Count | on repart de la table des genres pour garder les genres vides |
| 7 | `SearchAsync` | Where chaînés | filtres optionnels, une seule requête, insensible à la casse |
| 8 | `CanDeleteGenreAsync` | Any, All | `All` est vrai sur une séquence vide : test d'existence du genre d'abord |
| 9 | `GetLastRentalsAsync` | OrderByDescending, Take | `ThenByDescending(Id)` pour un ordre déterministe |
| 10 | `GetMostRentedMoviesAsync` | GroupBy, Take | classement en base de location, puis un seul `IN` dans le catalogue |
| 11 | `GetNeverRentedMoviesAsync` | Contains | `NOT IN` ; par lots si la liste devient énorme |
| 12 | `GetAverageRentalsPerCustomerAsync` | Average, Count | les clients sans location comptent pour 0 |

SQL de la requête n°4 (`ToQueryString()`, page 2, 3 films par page) : la pagination est dans une sous-requête.

```sql
SELECT m0.Id, m0.GenreId, m0.IsAvailable, m0.Name, g.Id, g.Name
FROM (
    SELECT m.Id, m.GenreId, m.IsAvailable, m.Name
    FROM movies AS m
    WHERE m.IsAvailable AND (m.GenreId = @genreId)
    ORDER BY m.Name, m.Id
    LIMIT 3 OFFSET 3
) AS m0
INNER JOIN genres AS g ON m0.GenreId = g.Id
ORDER BY m0.Name, m0.Id
```

`OFFSET = (page - 1) × pageSize` (films ignorés), `LIMIT = pageSize`. Le filtre et le tri sont dans la sous-requête : la base découpe la page **avant** la jointure.

**`ToList()` placé trop tôt** (version fautive volontaire) : une seule requête **sans** `WHERE`, `ORDER BY` ni `LIMIT`, qui rapatrie les 11 films, puis filtre, trie et pagine en mémoire. Le résultat affiché est identique : l'erreur ne se voit qu'au coût. Exécution **différée** (on construit un arbre d'expression, traduit en SQL à l'énumération) contre exécution **immédiate** (`ToList()` force l'exécution, la suite se passe en LINQ to Objects).

</details>

<details>
<summary><b>I.6, Q4 : un service qui traverse deux contextes</b></summary>

Un `JOIN` s'exécute sur un seul serveur et une seule connexion ; EF Core traduit une requête LINQ en un seul SQL pour **un seul contexte**. Essai réel d'un `Join` entre `Rentals` et `movies` :

```text
Cannot use multiple context instances within a single query execution.
```

Stratégie en deux requêtes (`GetRentalHistoryAsync`) :

1. lire les locations du client (base de location) ;
2. collecter les `MovieId` distincts et lire tous les titres en **une seule** requête `WHERE Id IN (...)` (catalogue) ;
3. rapprocher en mémoire avec un dictionnaire (« (film supprimé) » si le film n'existe plus, car aucune clé étrangère ne protège `Rental.MovieId`).

| | N+1 (une requête par location) | Deux requêtes |
|---|---|---|
| 4 locations | 5 requêtes | 2 |
| 1 000 locations | 1 001 requêtes | 2 |

Limites : la liste du `IN` peut devenir longue (pagination ou lots) ; aucune transaction ne couvre les deux lectures ; variante : stocker le titre dans `Rental` (dénormalisation).

</details>

<details>
<summary><b>I.7, Q5 : durées de vie et captive dependency</b></summary>

`MovieService` dépend de `IMovieRepository`, qui dépend de `CatalogDbContext` : trois services *scoped*. Enregistré en **singleton**, `MovieService` garde pour toujours le repository et le contexte du moment de sa création : c'est une **captive dependency**.

- **En développement**, la validation des durées de vie bloque le démarrage : `Cannot consume scoped service 'IMovieRepository' from singleton 'IMovieService'`.
- **Validation désactivée** (`ValidateScopes` et `ValidateOnBuild` à `false`) : l'application démarre, mais deux scopes en parallèle donnent `A second operation was started on this context instance` (30 manches sur 30 en erreur), car `DbContext` n'est pas thread-safe.
- Autres conséquences : suivi des changements qui grossit, entités périmées, connexion jamais libérée, erreurs intermittentes.

Règle : un service ne dépend que de services de durée de vie **au moins égale** à la sienne. Solution : garder les services en *scoped* ; si un singleton a besoin d'un service scoped, il injecte `IServiceScopeFactory` ou `IDbContextFactory<T>`. C'est aussi pour cela que `ReviewService` n'est plus un singleton.

</details>

### Partie II : Identity

<details>
<summary><b>II.1, Q6 : où placer Identity ?</b></summary>

| Option | Décision | Raison |
|---|---|---|
| Dans `CatalogDbContext` | Rejetée | Le catalogue est une donnée de référence publique : identifiants et hachages de mots de passe n'ont rien à y faire. |
| Dans `RentalDbContext` | Rejetée | Un `Customer` est une entité métier, un `ApplicationUser` une identité. Un admin est un utilisateur sans client. Les regrouper inviterait une vraie clé étrangère User → Customer. |
| **`AppIdentityDbContext` dédié** | **Retenue** | Une responsabilité par contexte, un historique de migrations propre (`Migrations/Identity`), une mise à jour d'Identity ne touche pas les deux autres contextes. |

`ApplicationUser : IdentityUser` ajoute `City` (string) et `CustomerId` (`int?`). **Pas de clé étrangère** sur `CustomerId` : `Customers` est dans `RentalDatabase` et `AspNetUsers` dans `IdentityDatabase` ; EF Core ne peut pas non plus modéliser une relation entre deux contextes. L'intégrité est la responsabilité de l'application, et le champ est nullable (l'admin n'a pas de client).

```csharp
builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
});
```

```powershell
dotnet ef migrations add InitialIdentity --context AppIdentityDbContext --output-dir Migrations/Identity
dotnet ef database update --context AppIdentityDbContext
dotnet aspnet-codegenerator identity -dc TP2.Data.AppIdentityDbContext --files "Account.Register;Account.Login;Account.Logout"
```

Les pages scaffoldées utilisent `ApplicationUser`, le champ **Ville** est ajouté à l'inscription (`InputModel`, vue, `OnPostAsync`), et la navbar affiche Inscription et Connexion ou « Bonjour, … » et Déconnexion.

</details>

<details>
<summary><b>Q7 : ordre des middlewares</b></summary>

```csharp
app.UseRouting();
app.UseAuthentication();   // qui êtes-vous ? (lit le cookie, remplit HttpContext.User)
app.UseAuthorization();    // avez-vous le droit ? (évalue [Authorize])
app.MapStaticAssets();
app.MapControllerRoute(...);
app.MapRazorPages();
```

**Test** : `[Authorize]` temporaire sur `Home/Privacy`, puis les deux ordres. Avec l'ordre **inversé**, l'autorisation s'exécute alors que l'utilisateur est encore anonyme : la page protégée renvoie vers la connexion même pour un utilisateur déjà connecté, alors que la navbar, rendue après l'authentification, affiche « Bonjour, … ». Sans `MapRazorPages()`, `/Identity/Account/Login` répond 404.

</details>

<details>
<summary><b>II.2, Q8 : deux écritures dans deux bases</b></summary>

À l'inscription, il faut écrire l'utilisateur (`IdentityDatabase`) puis le `Customer` (`RentalDatabase`), sans transaction commune. Si la seconde écriture échoue, il reste un utilisateur sans client.

- **Compensation** : supprimer l'utilisateur si le client n'est pas créé. Cohérent, mais la compensation peut elle-même échouer, et l'utilisateur perd son inscription pour une panne passagère.
- **Création paresseuse** : créer le client à la première location. Simple, mais seule elle contredit le scénario « utilisateur + client créés » à l'inscription.

**Implémentation retenue : hybride.** `UserCustomerService.EnsureCustomerAsync` (idempotente, ne lève jamais) crée le client juste après l'utilisateur et renseigne `CustomerId`. En cas d'échec, l'inscription n'est **pas** annulée (`CustomerId` reste `NULL`). À la première location, le même appel **répare** le lien ; un client orphelin est retrouvé par e-mail et réutilisé, jamais dupliqué.

```csharp
var result = await _userManager.CreateAsync(user, Input.Password);
if (result.Succeeded)
{
    await _userCustomerService.EnsureCustomerAsync(user);   // seconde base : un échec n'annule pas l'inscription
    await _userManager.AddToRoleAsync(user, "Customer");
}
```

</details>

<details>
<summary><b>II.3 : rôles, administrateur et User Secrets</b></summary>

Au démarrage, `IdentitySeeder` : crée les rôles `Admin` et `Customer`, donne `Customer` aux utilisateurs sans rôle, puis crée `admin@cinema.local` s'il est absent. Le mot de passe est lu par `IConfiguration` (clé `SeedAdmin:Password`) :

| Environnement | Source |
|---|---|
| Développement | **User Secrets** (`dotnet user-secrets set`), fichier JSON hors du dépôt |
| Production | variable d'environnement `SeedAdmin__Password`, sans changer le code |

Le mot de passe n'apparaît ni dans le code ni dans `appsettings.json` (seul l'e-mail y est). Contrôle : `git grep -n "<mot de passe>"` ne renvoie rien. Limite : le fichier de secrets est du JSON **non chiffré**, une commodité de développement ; en production, on utilise un vrai gestionnaire de secrets.

Un administrateur déjà créé garde son ancien hachage : pour changer son mot de passe, on change le secret, on supprime la ligne dans `AspNetUsers`, puis on relance pour que le seeder le recrée.

</details>

<details>
<summary><b>II.4, Q9 : autorisation</b></summary>

| Ressource | Règle | Mise en œuvre |
|---|---|---|
| Liste et détails des films | Anonyme | `[AllowAnonymous]` sur `Index`, `Details`, `ByRelease` |
| Création, édition, suppression de Movie | Admin | `[Authorize(Roles = "Admin")]` sur **chaque** action, GET **et** POST |
| Genre | Admin | `[Authorize(Roles = "Admin")]` sur la classe, `[AllowAnonymous]` sur `Index` |
| Clients | Admin | `[Authorize(Roles = "Admin")]` sur la classe |
| Louer, Mes locations | Authentifié | `[Authorize]` sur `RentalController` |
| Liste des utilisateurs (e-mail, ville) | Admin | `UserManagementController`, via `UserManager` |

Piège évité : plusieurs `[Authorize]` sur une classe et une action se combinent par **ET**, seul `[AllowAnonymous]` surcharge. D'où l'attribut au niveau de chaque action pour `MovieController`.

**Q9.** Sur `/Genre/Create`, les deux cas répondent par un **302**, mais vers des cibles différentes :

| Cas | Redirection | Sens |
|---|---|---|
| Non connecté | `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` | *challenge* (401) : « authentifiez-vous », retour à la page demandée après connexion |
| Connecté sans le rôle Admin | `/Identity/Account/AccessDenied?ReturnUrl=...` | *forbid* (403) : « identifié, mais non autorisé », se reconnecter ne change rien |

L'authentification par cookie traduit les 401 et 403 en redirections ; une API à jeton renverrait ces codes tels quels.

</details>

<details>
<summary><b>II.5 : louer un film (<code>POST /Rental/Louer/{movieId}</code>)</b></summary>

Le client vient de l'**utilisateur connecté**, jamais d'un champ du formulaire. L'ancienne action `Movie/Rent` (qui acceptait un `customerId` libre) a été **supprimée**, pas seulement masquée.

```mermaid
sequenceDiagram
    actor U as Utilisateur connecté
    participant R as RentalController
    participant UC as UserCustomerService
    participant S as RentalService
    participant K as Catalogue
    participant L as Location
    U->>R: POST /Rental/Louer/{movieId}
    R->>UC: EnsureCustomerAsync (répare le lien si besoin)
    R->>S: RentMovieAsync(movieId, customerId)
    S->>L: déjà loué par ce client ?
    S->>K: UPDATE IsAvailable=0 WHERE Id AND IsAvailable=1
    alt 0 ligne modifiée
        S-->>R: « Ce film n'est plus disponible. »
    else réservé
        S->>L: INSERT Rental
        alt échec
            S->>K: compensation, IsAvailable=1
        end
    end
    R-->>U: redirection vers Mes locations
```

Règle métier ajoutée (scénario III.5) : un client ne peut pas louer deux fois le même film (« Vous avez déjà loué ce film. »). `MesLocations` ne renvoie que les locations du client courant.

</details>

<details>
<summary><b>Q10 : concurrence (deux clients, le même film)</b></summary>

**Scénario du défaut** (flux naïf : lire, tester, écrire) : Alice lit `IsAvailable = true` ; Bob lit `true` avant qu'Alice écrive ; Alice écrit `false` et insère `Rental(Alice)` ; Bob, qui croit le film libre, écrit `false` et insère `Rental(Bob)`. Résultat : **deux locations pour un seul exemplaire** (*check-then-act*). Aucune transaction ne couvre les deux bases.

**Protection (concurrence optimiste)** : `[ConcurrencyCheck]` sur `Movie.IsAvailable`, et `TryReserveAsync` qui fait le test et l'écriture en **une seule instruction** :

```csharp
public async Task<bool> TryReserveAsync(int movieId) =>
    await _set.Where(m => m.Id == movieId && m.IsAvailable)
              .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false)) == 1;   // 1 = gagnant, 0 = perdant
```

Banc d'essai (deux requêtes entrelacées par un rendez-vous asynchrone, retiré ensuite du dépôt) :

| Cas | SQL envoyé (extrait) | Résultat |
|---|---|---|
| A. Flux naïf | `UPDATE movies SET IsAvailable = FALSE WHERE Id = @id` | **2 locations** (défaut reproduit) |
| B. Entité suivie + `[ConcurrencyCheck]` | `UPDATE ... WHERE Id = @p1 AND IsAvailable = @p2; SELECT ROW_COUNT();` | `DbUpdateConcurrencyException` pour la perdante, 1 location |
| C. `TryReserveAsync` (production) | `UPDATE ... WHERE Id = @id AND IsAvailable` | 20 manches sur 20 avec exactement 1 location |

**Comportement attendu à l'exception** : la perdante est refusée avec un message métier (« Ce film n'est plus disponible. »), sans erreur 500 ; aucun `Rental` n'est créé, car l'écriture dans le catalogue précède celle de la location ; pas de nouvelle tentative aveugle (le résultat serait le même). Limite : un jeton booléen souffre du problème **ABA** ; avec des retours de films, un numéro de version serait préférable (MySQL n'a pas de `rowversion` natif). Le banc d'essai n'est plus dans le dépôt : la preuve est dans le compte rendu.

</details>

<details>
<summary><b>Q11 : lire la location d'un autre client (IDOR)</b></summary>

**Faille.** Une première version de `Details(int id)` cherchait la location par son seul identifiant. Connecté en `saif@gmail.com`, l'URL `/Rental/Details/6` affichait la location de `souhayl@gmail.com` ; les identifiants étant consécutifs, un simple compteur lit toutes les locations. `[Authorize]` ne protège pas : il vérifie l'authentification, **pas la propriété de l'objet**.

**Nom de la vulnérabilité** : **IDOR** (*Insecure Direct Object Reference*), ou **BOLA**, catégorie OWASP **A01:2021 Broken Access Control** (CWE-639).

**Correction** : le contrôle est dans la requête, côté service, et le client vient de l'utilisateur connecté.

```csharp
var r = await _rentals.Query()
    .Where(x => x.Id == rentalId && x.CustomerId == customerId)   // propriété vérifiée dans le WHERE
    .FirstOrDefaultAsync();
// null : la location n'existe pas OU appartient à quelqu'un d'autre -> même 404, rien n'est révélé
```

Un **404** plutôt qu'un 403 : avec un 403, l'attaquant apprendrait que la location existe. Cacher le lien ou utiliser des GUID ne suffit pas (un identifiant qui fuit redonnerait l'accès) : seul le contrôle serveur protège. La version vulnérable n'est plus dans le code ; `git grep "VULNERABLE"` ne renvoie rien.

</details>

## Scénario de validation (partie III)

Les captures sont dans [`Screenshots/`](Screenshots/), à la racine du projet. Chaque ligne du scénario du sujet y a au moins une capture.

| N° | Scénario | Résultat attendu | Capture |
|---|---|---|---|
| 1 | Anonyme ouvre le catalogue | Liste affichée, pas de lien « Mes locations » | [Senario 1](Screenshots/Senario%201.png) |
| 2 | Anonyme tente `/Rental/MesLocations` | Redirection vers la connexion (`ReturnUrl`) | [Senario 2](Screenshots/Senario%202.png) |
| 3 | Inscription avec ville | Utilisateur et client créés | [3.1](Screenshots/Senario%203.1.png), [3.2](Screenshots/Senario%203.2.png), [3.3](Screenshots/Senario%203.3.png) |
| 4 | Client loue un film disponible | Location créée, film indisponible | [4.1](Screenshots/Senario%204.1.png), [4.2](Screenshots/Senario%204.2.png) |
| 5 | Même client loue le même film | Refus avec message métier | [5.1](Screenshots/Senario%205.1.png), [5.2](Screenshots/Senario%205.2.png) |
| 6 | Client tente `Genre/Create` | Accès refusé | [Senario 6](Screenshots/Senario%206.png) |
| 7 | Admin crée un genre | Succès | [7.1](Screenshots/Senario%207.1.png), [7.2](Screenshots/Senario%207.2.png) |
| 8 | Admin ouvre la liste des utilisateurs | E-mails et villes affichés | [Senario 8](Screenshots/Senario%208.png) |

<details>
<summary><b>Aperçu des captures (cliquer pour déplier)</b></summary>

| | |
|---|---|
| **1.** Anonyme, catalogue<br>![Scénario 1](Screenshots/Senario%201.png) | **2.** Redirection vers la connexion<br>![Scénario 2](Screenshots/Senario%202.png) |
| **3.1** Inscription<br>![Scénario 3.1](Screenshots/Senario%203.1.png) | **3.2** Après inscription<br>![Scénario 3.2](Screenshots/Senario%203.2.png) |
| **3.3** Utilisateur et client en base<br>![Scénario 3.3](Screenshots/Senario%203.3.png) | **4.1** Location<br>![Scénario 4.1](Screenshots/Senario%204.1.png) |
| **4.2** Bases mises à jour<br>![Scénario 4.2](Screenshots/Senario%204.2.png) | **5.1** Refus<br>![Scénario 5.1](Screenshots/Senario%205.1.png) |
| **5.2** Pas de doublon<br>![Scénario 5.2](Screenshots/Senario%205.2.png) | **6.** Accès refusé<br>![Scénario 6](Screenshots/Senario%206.png) |
| **7.1** Admin, création du genre<br>![Scénario 7.1](Screenshots/Senario%207.1.png) | **7.2** Genre créé<br>![Scénario 7.2](Screenshots/Senario%207.2.png) |
| **8.** Liste des utilisateurs<br>![Scénario 8](Screenshots/Senario%208.png) | |

</details>

**Rejouer le scénario soi-même.** Comptes : `admin@cinema.local` (mot de passe dans User Secrets) et un client inscrit via `/Identity/Account/Register`. Pour le scénario 5, ouvrir la même fiche de film dans **deux onglets** avant de louer : le bouton « Louer » disparaît une fois le film loué, et l'onglet périmé permet de reposter. Les requêtes de vérification :

```sql
SELECT Email, City, CustomerId FROM identitydatabase.aspnetusers;
SELECT * FROM rentaldatabase.Customers;
SELECT * FROM rentaldatabase.Rentals ORDER BY Id DESC;
SELECT Id, Name, IsAvailable FROM testdatabaseconnection.movies;
```

## Routes et autorisations

| URL | Accès | Rôle |
|---|---|---|
| `/Movie`, `/Movie/Details/{id}` | Anonyme | Liste (tri, pagination) et détails |
| `/Movie/Create`, `/Edit/{id}`, `/Delete/{id}` | Admin | CRUD des films |
| `/Genre` | Anonyme | Liste des genres |
| `/Genre/Create` | Admin | Création d'un genre |
| `/Customer`, `/Customer/Light`, `/Customer/Create` | Admin | Clients : `Include`, `Select`, ajout |
| `/UserManagement` | Admin | Utilisateurs, e-mails et villes |
| `/Rental/MesLocations` | Authentifié | Locations de l'utilisateur courant |
| `/Rental/Louer/{movieId}` (POST) | Authentifié | Location |
| `/Rental/Details/{id}` | Authentifié | Détail d'**une de ses** locations (404 sinon) |
| `/Review/ByMovie/{id}`, `/Review/Average/{id}` | Anonyme | Avis MongoDB et moyenne (JSON) |
| `/Identity/Account/Register`, `/Login`, `/Logout` | Anonyme | Pages Identity scaffoldées |

## Décisions de conception

| Décision | Raison |
|---|---|
| Fabrique entité → contexte pour les repositories | Les services ne connaissent pas le contexte (règle de dépendance). |
| Un Unit of Work par contexte | Chaque contexte valide ses propres écritures ; aucune transaction n'existe entre deux bases. |
| `IReviewRepository` sans héritage du générique | MongoDB ne respecte pas le contrat (pas de suivi, pas d'unité de travail). |
| Services en *scoped* | Ils dépendent de repositories *scoped* (Q5). |
| Identity dans un troisième contexte | Une responsabilité par contexte, historique de migrations indépendant (Q6). |
| `CustomerId` sans clé étrangère | Les deux tables sont dans deux bases. |
| Création du client hybride (inscription + réparation paresseuse) | Rien n'est perdu en cas d'échec de la seconde écriture, et le scénario « utilisateur et client créés » est respecté (Q8). |
| Client déduit de l'utilisateur connecté | Un client ne peut pas louer au nom d'un autre. |
| Réservation par `UPDATE ... WHERE IsAvailable` | La concurrence est réglée par la base, sans verrou ni lecture préalable (Q10). |
| 404 plutôt que 403 sur la location d'un autre | Ne révèle pas l'existence de l'objet (Q11). |
| `Customer` : `[Authorize(Roles = "Admin")]` | Le sujet ne le liste pas, mais le contrôleur expose noms et e-mails. |
| Mot de passe admin dans User Secrets | Jamais dans le code ni dans un fichier versionné. |

## Difficultés rencontrées

| Problème | Cause et solution |
|---|---|
| Dossier TP 4 contenant un sous-dossier « TP 3 » | `Copy-Item` vers une cible existante copie *à l'intérieur* : cible supprimée puis recopiée, ancien `.git` retiré. |
| 13 erreurs CS0246 après le déplacement dans `Data/` | Espace de noms `TP2.Data` non importé (contrôleur et fichiers de migration) : `using` ajouté, script PowerShell pour les migrations. |
| CS0101 / CS0111 (types définis deux fois) | `GenreService.cs` contenait le code de `CustomerService` (copier-coller). |
| `UseAuthentication` et `MapRazorPages` absents | `/Identity/Account/Login` répondait 404 : lignes ajoutées au pipeline. |
| Outil `dotnet-aspnet-codegenerator` en version 10 | Conflit avec EF Core 9 (NU1605) : version 9.x, packages Identity en 9.0.*. |
| `UserCustomerService` introuvable (CS0246) | Fichier enregistré sans l'extension `.cs`. |
| Rôles créés mais jointure vide | Le seeder quittait (`return`) avant d'affecter les rôles quand le mot de passe était absent : affectation placée avant la création de l'admin. |
| `[Authorize]` manquant sur les GET, sur `Genre` et sur `Customer` | Détecté par la matrice de tests (anonyme, client, admin) : attributs ajoutés sur chaque action. |
| Accents illisibles (`DÃ©tails`, `LouÃ©`) | Fichiers enregistrés avec un mauvais encodage : réenregistrés en UTF-8, scripts réécrits avec .NET. |
| `<td>` hors de `<tr>` dans *Mes locations* | Cellule mal placée et sans en-tête : vue corrigée. |
| Erreur #1146 dans phpMyAdmin | Requête lancée dans la mauvaise base : noms qualifiés (`rentaldatabase.Customers`). |

## Limites connues

- **Boutons d'administration visibles aux anonymes** (Nouveau film, Modifier, Supprimer) sur la liste des films. La sécurité tient (le clic redirige vers la connexion, le serveur refuse), mais c'est une limite d'ergonomie : `@if (User.IsInRole("Admin"))` les masquerait.
- **Formulaire d'avis** : il propose encore un choix de client et accepte les anonymes. C'est la même classe de faille que Q11 (un avis au nom d'un autre) ; la correction serait de déduire le client de l'utilisateur connecté.
- **Compensation non garantie** : si elle échoue aussi, le film reste bloqué (journalisé en `LogCritical`). Un pattern outbox ou une saga serait la solution robuste.
- **Jeton de concurrence booléen** : sujet au problème ABA si les films pouvaient être rendus.
- **User Secrets** : fichier non chiffré, réservé au développement.
- **Pas de tests automatisés** : la validation est faite à la main (scénario, matrice d'autorisation, banc d'essai Q10 retiré du dépôt).

## Questions probables et réponses

<details>
<summary><b>Pourquoi un troisième DbContext pour Identity ?</b></summary>

Le catalogue est une donnée publique et la location une donnée métier : les identifiants et hachages n'ont leur place dans aucun des deux. Un contexte dédié a son propre historique de migrations, donc une mise à jour d'Identity ne touche pas les deux autres.

</details>

<details>
<summary><b>Pourquoi pas de clé étrangère entre <code>ApplicationUser</code> et <code>Customer</code> ?</b></summary>

Une contrainte est appliquée par un seul moteur dans une seule base, et EF Core ne peut pas modéliser une relation entre deux contextes. Les deux tables sont dans deux bases : l'intégrité est vérifiée par le code (`EnsureCustomerAsync`).

</details>

<details>
<summary><b>Que se passe-t-il si la création du client échoue à l'inscription ?</b></summary>

L'inscription n'est pas annulée : l'utilisateur existe, `CustomerId` reste `NULL`. À sa première location, `EnsureCustomerAsync` répare le lien (idempotent, un client orphelin est retrouvé par e-mail et réutilisé).

</details>

<details>
<summary><b>Pourquoi l'ordre de <code>UseAuthentication</code> et <code>UseAuthorization</code> compte-t-il ?</b></summary>

L'authentification remplit `HttpContext.User` à partir du cookie ; l'autorisation évalue ensuite `[Authorize]` sur cet utilisateur. Inversés, le contrôle se fait sur un utilisateur encore anonyme : la page protégée renvoie vers la connexion même pour quelqu'un de connecté.

</details>

<details>
<summary><b>Différence entre non connecté et connecté sans le bon rôle ?</b></summary>

Deux 302 différents : `Login?ReturnUrl=...` (*challenge*, il faut s'authentifier) contre `AccessDenied?ReturnUrl=...` (*forbid*, identifié mais non autorisé). Une API à jeton renverrait 401 et 403.

</details>

<details>
<summary><b>Comment évite-t-on une double location ?</b></summary>

Par l'`UPDATE ... WHERE Id = @id AND IsAvailable` : test et écriture en une seule requête, donc un seul des deux clients obtient une ligne modifiée. L'autre reçoit « Ce film n'est plus disponible ». Banc d'essai : 20 manches sur 20 avec exactement une location.

</details>

<details>
<summary><b>Qu'est-ce qu'un IDOR, et comment l'avez-vous corrigé ?</b></summary>

Une référence directe non sécurisée à un objet : changer l'identifiant dans l'URL donne accès à l'objet d'un autre. `[Authorize]` vérifie l'authentification, pas la propriété. Le correctif est un contrôle serveur dans la requête (`Id = @id AND CustomerId = @customerId`), avec le même 404 pour « absent » et « pas à vous ».

</details>

<details>
<summary><b>Pourquoi le mot de passe admin n'est-il pas dans <code>appsettings.json</code> ?</b></summary>

Ce fichier est versionné. User Secrets garde la valeur hors du dépôt en développement, et une variable d'environnement la fournit en production, sans changer le code.

</details>

<details>
<summary><b>Pourquoi le <code>ToList()</code> trop tôt est-il un problème alors que le résultat est identique ?</b></summary>

Il rapatrie toute la table (11 films au lieu de 3 de la page) puis filtre, trie et pagine en mémoire. Le résultat est le même, le coût non : avec un million de films, un million de lignes lues à chaque page.

</details>

## Checklist de validation

- [ ] `dotnet build` : 0 erreur
- [ ] `Select-String -Path "Controllers\*.cs", "Services\*.cs" -Pattern "DbContext"` : aucun résultat
- [ ] Trois bases MySQL, chacune avec son propre `__efmigrationshistory`
- [ ] `identitydatabase` contient les tables `AspNet*`, avec les colonnes `City` et `CustomerId`
- [ ] Un mot de passe faible (`abc`) est refusé à l'inscription
- [ ] `aspnetroles` contient `Admin` et `Customer`, et `admin@cinema.local` a le rôle `Admin`
- [ ] `git grep` du mot de passe admin ne renvoie rien
- [ ] Anonyme : `/Movie` accessible, `/Rental/MesLocations` redirige vers la connexion
- [ ] Client : `/Genre/Create`, `/Customer` et `/UserManagement` renvoient « Accès refusé »
- [ ] Admin : `/UserManagement` affiche e-mails et villes
- [ ] Louer un film : une ligne dans `Rentals`, `IsAvailable = 0`, redirection vers *Mes locations*
- [ ] Reposter la même location : « Vous avez déjà loué ce film. »
- [ ] `/Rental/Details/{id}` d'un autre client : 404 ; de soi-même : la page
- [ ] Les captures `Senario 1` à `Senario 8` sont dans `Screenshots/`

## Auteur

**Haddar Souhayl** : GL3/2, TP4 – Frameworks de développement.
