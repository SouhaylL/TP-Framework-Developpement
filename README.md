<div align="center">

# 🎬 AspCoreFirstApp

### TP1 – ASP.NET Core MVC & systèmes de routage
*Frameworks de développement · 2026-2027*

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91?logo=dotnet&logoColor=white)
![Razor](https://img.shields.io/badge/View%20Engine-Razor-0078D4)
![Status](https://img.shields.io/badge/TP-terminé%20✔-success)

[Objectifs](#-objectifs) •
[Architecture](#-architecture) •
[Démarrage](#-démarrage-rapide) •
[Routage](#-routage) •
[ViewModel](#-viewmodel) •
[Questions du TP](#-réponses-aux-questions-du-tp) •
[Avancement](#-avancement)

</div>

---

## 🎯 Objectifs

- Comprendre les notions de base d'une application **ASP.NET Core MVC**
- Consolider le **routage** (conventionnel et par attributs)
- Manipuler plusieurs modèles dans une même vue grâce aux **ViewModels**

---

## 🧱 Architecture

### Le pattern MVC

```mermaid
flowchart LR
    B([🌐 Navigateur]) -->|1. Requête HTTP| R{Routage}
    R -->|2. Contrôleur + Action| C[🎮 Controller]
    C -->|3. Récupère| M[(📦 Model)]
    M -->|4. Données| C
    C -->|5. Passe le modèle| V[🖼️ View Razor]
    V -->|6. Réponse HTML| B
```

| Couche | Rôle | Dans ce projet |
|---|---|---|
| **M**odel | Données + règles métier | `Movie`, `Customer`, `MovieCustomerViewModel` |
| **V**iew | Génération du HTML (Razor) | `Views/Movie/*.cshtml` |
| **C**ontroller | Reçoit la requête, orchestre | `MovieController`, `HomeController` |

### Structure du projet

```text
AspCoreFirstApp/
├── Controllers/
│   ├── HomeController.cs
│   └── MovieController.cs
├── Models/
│   ├── Movie.cs
│   ├── Customer.cs
│   ├── MovieCustomerViewModel.cs
│   └── ErrorViewModel.cs
├── Views/
│   ├── Home/        (Index, Privacy)
│   ├── Movie/       (Index, Details, MovieDetails)
│   ├── Shared/
│   ├── _ViewImports.cshtml
│   └── _ViewStart.cshtml
├── images/          (inception, matrix, interstellar, bladerunner)
├── wwwroot/
├── appsettings.json
└── Program.cs
```

---

## 🚀 Démarrage rapide

**Prérequis :** [.NET SDK 10.0](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/<ton-user>/<ton-repo>.git
cd <ton-repo>/AspCoreFirstApp
dotnet restore
dotnet run
```

Puis ouvrir l'URL affichée dans la console (ex. `http://localhost:5xxx`).

---

## 🧭 Routage

> 💡 **À retenir**
> - `MapControllerRoute()` → routage **conventionnel** : une règle globale pour tous les contrôleurs.
> - `MapControllers()` → active le routage **par attributs** (`[Route]`, `[HttpGet]`…).

### Routage conventionnel (`Program.cs`)

```csharp
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

### Routes de l'application

> ⚠️ Adapter ce tableau à tes routes exactes.

| URL | Contrôleur | Action | Résultat |
|---|---|---|---|
| `/Movie` ou `/Movie/Index` | `MovieController` | `Index` | Liste des films |
| `/Movie/Edit/1` | `MovieController` | `Edit(int id)` | `Test Id1` |
| `/Movie/released/2020/03` | `MovieController` | `ByRelease(year, month)` | Films par date de sortie |
| `/Movie/released/2020` | `MovieController` | `ByRelease(year, month?)` | Mois optionnel |
| `/Movie/CustomerDetails/1` | `MovieController` | `CustomerDetails(int id)` | Nom du client ou *Client introuvable* |

### Route `ByRelease` avec contraintes

```csharp
[Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
public IActionResult ByRelease(int year, int? month)
{
    return Content($"Année : {year} / Mois : {(month.HasValue ? month.ToString() : "tous")}");
}
```

<details>
<summary>🧪 <b>Cas de test (clique pour déplier)</b></summary>

| URL | Attendu |
|---|---|
| `/Movie/released/2020/03` | ✅ 200 – année 2020, mois 3 |
| `/Movie/released/2020` | ✅ 200 – mois optionnel |
| `/Movie/released/20/03` | ❌ 404 – `year` doit avoir 4 chiffres |
| `/Movie/released/2020/13` | ❌ 404 – `month` hors de [1, 12] |
| `/Movie/released/abcd/03` | ❌ 404 – `year` n'est pas un entier |

</details>

---

## 🧩 ViewModel

Une vue Razor ne déclare **qu'un seul** `@model`. Pour afficher un film **et** ses clients, on les regroupe dans un ViewModel :

```csharp
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; }
    public List<Customer> Customers { get; set; }
}
```

```razor
@model MovieCustomerViewModel

<h2>@Model.Movie.Name</h2>
<ul>
@foreach (var c in Model.Customers)
{
    <li>@c.Name</li>
}
</ul>
```

```mermaid
flowchart LR
    A[Movie] --> VM[MovieCustomerViewModel]
    B["List&lt;Customer&gt;"] --> VM
    VM -->|@model unique| V[View Razor]
```

---

## 📝 Réponses aux questions du TP

<details>
<summary><b>Q2 – Que se passe-t-il avec <code>/Movie/released/2020</code> ? Comment rendre <code>month</code> optionnel ?</b></summary>

<br>

Si `month` est obligatoire dans le template de route, l'URL ne correspond à aucune route → **404**.
Pour le rendre optionnel, on ajoute `?` dans le template (`{month?}`) **et** on utilise un type nullable dans l'action (`int? month`).

</details>

<details>
<summary><b>Q4 – Rôle de <code>MapControllers()</code> vs <code>MapControllerRoute()</code></b></summary>

<br>

| | `MapControllerRoute()` | `MapControllers()` |
|---|---|---|
| Type | Routage conventionnel | Routage par attributs |
| Définition | Une règle globale dans `Program.cs` | Sur chaque contrôleur/action (`[Route]`) |
| Nécessaire si… | Les actions n'ont pas d'attribut de route | Les actions utilisent `[Route]` / `[HttpGet]` |

Les deux peuvent coexister dans la même application.

</details>

<details>
<summary><b>Q4 – Routage par attributs vs conventionnel : avantages et inconvénients</b></summary>

<br>

| Critère | Par attributs | Conventionnel |
|---|---|---|
| **Lisibilité** | ✅ La route est à côté de l'action | ❌ Il faut consulter `Program.cs` |
| **Granularité** | ✅ URL précises, contraintes par action | ❌ Une règle générale pour tous |
| **Maintenance** | ⚠️ Routes dispersées dans plusieurs fichiers | ✅ Centralisé en un seul endroit |
| **API REST** | ✅ Très adapté (verbes HTTP, URL sémantiques) | ❌ Moins adapté |
| **Vues MVC classiques** | ⚠️ Verbeux | ✅ Idéal (`/{controller}/{action}/{id?}`) |

</details>

<details>
<summary><b>Q5 – Pourquoi ne peut-on pas utiliser <code>@model Movie</code> et <code>@model List&lt;Customer&gt;</code> dans la même vue ?</b></summary>

<br>

Une vue Razor est typée par **un seul** modèle (`@model` ne peut être déclaré qu'une fois, la vue héritant de `RazorPage<TModel>`).
Le **ViewModel** résout ce problème : c'est une classe dédiée à la vue qui agrège plusieurs modèles dans un seul objet, sans polluer les classes du domaine.

</details>

---

## ✅ Avancement

- [x] Création du projet ASP.NET Core MVC
- [x] Modèle `Movie`
- [x] `MovieController` + vue `Index`
- [x] Action `Edit(int id)`
- [x] Action `ByRelease` (routage conventionnel + attributs)
- [x] Paramètre `month` optionnel
- [x] Contraintes de routes (`int`, `length(4)`, `range(1,12)`)
- [x] Routage par attributs sur `Index`, `Edit`, `ByRelease`
- [x] `MovieCustomerViewModel` + vue associée
- [x] Action `CustomerDetails(int id)`
- [x] Interfaces Razor : liste des films + détails (HTML/CSS)

---

## 🛠️ Technologies

- C# / .NET 10
- ASP.NET Core MVC
- Razor
- HTML5 / CSS3
- VS Code

---

<div align="center">

**Réalisé par :** *Haddar Souhayl GL3/2*  · 

⭐ *TP1 – Frameworks de développement*

</div>
