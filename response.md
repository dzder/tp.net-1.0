# Réponses — TP Repository & Unit of Work

## Q1. `InvalidOperationException` à la résolution de `IGenericRepository<T>`

### 1. Pourquoi l'erreur se produit

Pour fournir un `IGenericRepository<Genre>`, le conteneur DI doit construire `GenericRepository<Genre>`, donc trouver un service enregistré sous le type `DbContext`. Or `AddDbContext<ApplicationDbContext>()` et `AddDbContext<RentalDbContext>()` enregistrent chacun **leur type concret**, jamais le type de base. Le conteneur ne cherche pas parmi les classes dérivées, il échoue :

> ``InvalidOperationException: Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate 'CinemaApp.Repositories.GenericRepository`1[CinemaApp.Models.Genre]'.``



### 2. Solution retenue : deux repositories spécifiques par contexte
J'ai ajouté deux repositories, un pour chaque `DbContext` :

| Interface | Implémentation | Contexte injecté |
|---|---|---|
| `IApplicationRepository<T>` | `ApplicationRepository<T>` | `ApplicationDbContext` (`Movie`, `Genre`) |
| `IRentalRepository<T>` | `RentalRepository<T>` | `RentalDbContext` (`Customer`, `Rental`, `MembershipType`) |

Tous deux héritent de `GenericRepository<T>`, devenu une classe abstraite qui contient le code CRUD commun. Chaque constructeur demande un contexte concret, que le conteneur sait fournir :

Dans `Program.cs`, seuls ces deux repositories génériques sont enregistrés, à la place de `IGenericRepository<T>` :


### 3. Comparaison avec l'alternative `IGenericRepository<T, TContext>`


L'alternative demande moins de code, mais chaque service devrait nommer un `DbContext`, ce qui contredit la séparation Service → Repository → DbContext. Avec seulement deux contextes, une petite classe de plus par contexte est un coût acceptable.

**Limite commune :** le compilateur n'empêche pas de demander une entité au mauvais contexte (ex. `IApplicationRepository<Customer>`) ; l'erreur n'apparaît qu'à l'exécution.

---

## Q2. 

Il faut appeler `SaveChangesAsync()` dans une classe dédiée (**Unit of Work**, ex. `IUnitOfWork.CompleteAsync()`), déclenchée par le **service** (ou le contrôleur) à la fin du cas d'usage — **pas** dans le repository.
Appeler `SaveChangesAsync()` dans chaque méthode du repository empêche de regrouper plusieurs opérations sur différentes entités dans une **même transaction** : si la deuxième opération échoue, la première est déjà validée en base.


---

## Q3.

Faire hériter `IReviewRepository` d'`IGenericRepository` imposerait des méthodes inadaptées à MongoDB .

---

## Q4. 

Une requête LINQ est traduite en SQL par **un seul `DbContext`**.`RentalDbContext` ne connaît pas `Movie`, et `ApplicationDbContext` (le `CatalogDbContext` de l'énoncé) ne connaît pas `Rental` : EF Core ne peut donc pas générer de `JOIN` entre les deux. Si on essaie, il lève :

> `InvalidOperationException: Cannot use multiple context instances within a single query execution.`

1. **Requête 1 (`RentalDbContext`) :** charger les locations du client, triées par date.
2. **Requête 2 (`ApplicationDbContext`) :** charger en une seule fois les films concernés, avec `movieIds.Contains(m.Id)`, traduit en `WHERE Id IN (...)`.
3. **Assemblage en mémoire** avec un `Dictionary` (Id → titre).

### Risque à éviter : le « N+1 »
Appeler `GetByIdAsync(r.MovieId)` dans une boucle ferait 1 requête pour les locations, puis jusqu'à 1 par location : pour 100 locations de films différents, 101 requêtes au lieu de 2.



**Limite :** il n'y a pas de clé étrangère entre les deux bases. Un film loué peut donc avoir été supprimé du catalogue, d'où la valeur par défaut « Film supprimé ».
## Q5. 

L'application ne démarre pas, car ASP.NET Core y valide les durées de vie au démarrage (`ValidateScopes` et `ValidateOnBuild`) :

> `InvalidOperationException: Cannot consume scoped service 'CinemaApp.Repositories.IUnitOfWork' from singleton 'CinemaApp.Services.IMovieService'.`



### Captive dependency
C'est un service à durée de vie courte retenu par un service à durée de vie plus longue. Ici : `MovieService` (singleton) → `IUnitOfWork` (scoped) → `ApplicationDbContext` (scoped). Le singleton n'est construit qu'une fois et garde ses dépendances : le `DbContext`, prévu pour une seule requête, vit aussi longtemps que l'application. Et `DbContext` n'est pas thread-safe.

---



## Q6. Où placer Identity ?

Dans un contexte dédié, `AppIdentityDbContext : IdentityDbContext<ApplicationUser>`, avec sa propre base `CinemaIdentityDb`.

- **Séparation des responsabilités :** les comptes et les rôles ne relèvent ni du catalogue ni des locations. Les ajouter à `ApplicationDbContext` ou à `RentalDbContext` y mélangerait les tables `AspNet*` et les tables métier.
- **Indépendance :** Identity a ses propres migrations. On peut le faire évoluer, le sauvegarder ou restreindre l'accès à ses données sensibles (e-mails, hachages de mots de passe) sans toucher aux autres bases.
- **Inconvénient :** il n'y a ni clé étrangère, ni jointure, ni transaction simple entre `ApplicationUser` et `Customer`. `ApplicationUser.CustomerId` est donc une simple référence logique, dont l'application doit garantir la cohérence (voir Q8).

**Alternative :** mettre Identity dans `RentalDbContext` permettrait une vraie clé étrangère vers `Customer` et une seule transaction à l'inscription, mais couplerait l'authentification au métier.
