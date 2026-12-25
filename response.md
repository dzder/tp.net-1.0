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

## Q7. Pourquoi `UseAuthentication()` avant `UseAuthorization()` ?

Les middlewares s'exécutent dans l'ordre où ils sont déclarés :

- **`UseAuthentication`** lit le cookie et remplit `HttpContext.User` (qui est l'utilisateur ?).
- **`UseAuthorization`** vérifie ensuite si cet utilisateur a le droit d'accéder à la page (`[Authorize]`, rôles).

**Si on les inverse**, l'autorisation s'exécute alors que `HttpContext.User` est encore anonyme. Un utilisateur pourtant connecté est donc renvoyé vers la page de connexion à chaque page protégée. Il n'y a aucune erreur à la compilation ni au démarrage.


## Q8. Que se passe-t-il si la seconde écriture échoue ?

L'utilisateur est enregistré dans `CinemaIdentityDb`, puis le client dans `CinemaRentalDb`. Ce sont deux `SaveChanges` sur deux bases, sans transaction commune : si le second échoue, le premier **n'est pas annulé**. Dans ma première version, l'utilisateur voyait une page d'erreur alors que son compte existait. Il ne pouvait plus se réinscrire (email déjà pris) et n'avait pas de client (`CustomerId` null).

Il y a même une troisième écriture : `CustomerId` dans `ApplicationUser`. Si elle seule échoue, le client existe mais aucun compte ne pointe vers lui.

### Stratégie 1 : compensation

Si la création du client échoue, on supprime l'utilisateur (`UserManager.DeleteAsync`) et on demande de recommencer.

- **Avantage :** simple à comprendre ; après une compensation réussie, il n'y a pas de compte sans client.
- **Inconvénients :** la compensation peut échouer elle aussi, ou ne jamais s'exécuter si l'application s'arrête entre les deux écritures. De plus, une panne de la base de location empêche toute inscription.

### Stratégie 2 : création paresseuse

Un compte sans client est un état normal : le client est créé au plus tard à la première location.

- **Avantages :** rien à annuler ; l'inscription ne dépend pas de la base de location ; un échec est réparé à l'appel suivant.
- **Inconvénients :** `CustomerId` peut être null, et la création doit être **idempotente** pour ne pas créer de doublon.

### Choix : la création paresseuse

Elle est plus robuste, car elle reste correcte même si l'application s'arrête entre deux écritures. `CustomerService.GetOrCreateForUserAsync(user)` :

1. renvoie `user.CustomerId` s'il est déjà renseigné ;
2. sinon, cherche un client par `Customer.UserId` ;
3. sinon, crée le client ;
4. enregistre `CustomerId` dans l'utilisateur.

L'**index unique sur `Customer.UserId`** garantit au plus un client par compte. Si deux requêtes créent le client en même temps, la base refuse la seconde, qui relit alors le client existant.

La méthode est appelée à deux endroits :

- **À l'inscription**, pour que le client existe tout de suite dans le cas normal (scénario III.3). Un échec est journalisé, sans bloquer l'inscription.
- **À la location** (`Rental/Louer`), pour rattraper un échec précédent. L'utilisateur loue pour son propre compte : l'action ne reçoit aucun `customerId`.

`ApplicationUser.FullName` a été ajouté pour conserver le nom saisi, nécessaire si le client est créé plus tard. Migrations : `AddFullNameToUser` et `AddUserIdToCustomer`.

### Vérification

| Cas provoqué | Résultat |
|---|---|
| Base de location inaccessible pendant l'inscription | Compte créé, `CustomerId` null, erreur journalisée |
| Première location de ce compte, base rétablie | Client créé avec le bon nom, location enregistrée |
| Client créé mais `CustomerId` non enregistré | Client retrouvé par `UserId`, pas de doublon |
| Client créé en même temps par une autre transaction | Doublon refusé par l'index, client existant réutilisé |

## II.3 Rôles et compte administrateur

`Data/IdentitySeeder.cs`, appelé dans `Program.cs` après `builder.Build()`, crée au démarrage les rôles `Admin` et `Customer`, puis le compte administrateur, seulement s'ils sont absents.

**Pourquoi pas `HasData` comme au TP3 ?** Le hachage du mot de passe serait écrit dans une migration versionnée. Le seed passe donc par `RoleManager` et `UserManager`, qui hachent le mot de passe et appliquent la politique définie dans `Program.cs`.

**Lecture du mot de passe :** l'email n'est pas secret et se trouve dans `appsettings.json` (`Admin:Email`). Le mot de passe vient uniquement d'une variable d'environnement :

```csharp
var password = Environment.GetEnvironmentVariable("CINEMA_ADMIN_PASSWORD");
```

On la définit dans le terminal avant le premier lancement :

```powershell
$env:CINEMA_ADMIN_PASSWORD = "<mot de passe>"
dotnet run
```

- **Variable absente :** les rôles sont créés, un avertissement est journalisé et l'application démarre sans compte administrateur.
- **Compte déjà présent :** rien n'est modifié ; la variable n'est plus nécessaire.

**Rôle `Customer` :** `AccountController.Register` l'attribue à chaque nouvel inscrit avec `AddToRoleAsync`, avant de le connecter, pour que le cookie contienne déjà le rôle.

## Q9. Non connecté ou connecté sans le bon rôle

Réponses observées sur `GET /Genre/Create`, réservée au rôle `Admin` :

| | Non connecté | Connecté avec le rôle `Customer` |
|---|---|---|
| **Mécanisme ASP.NET Core** | *Challenge* | *Forbid* |
| **Code HTTP** | `302 Found` | `302 Found` |
| **`Location`** | `/Account/Login?ReturnUrl=%2FGenre%2FCreate` | `/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate` |
| **Page finale** | Connexion (`200`) | « Accès refusé » (`200`) |
| **Même requête en AJAX** | `401 Unauthorized` | `403 Forbidden` |

L'authentification par cookie remplace les codes 401 et 403 par une redirection 302 vers une page lisible, sauf pour les requêtes AJAX. Un visiteur non connecté est envoyé vers la connexion, car s'identifier peut suffire ; un utilisateur sans le bon rôle voit un refus, car se reconnecter avec le même compte ne changerait rien.

## Q10. Deux locations simultanées du même film

Résultats observés avec deux clients qui louent le même film au même instant (écritures retenues par un verrou SQL pour qu'elles se croisent) :

| | Avant | Après (`RowVersion` sur `Movie`) |
|---|---|---|
| **Premier client** | Location créée | Location créée |
| **Second client** | Location créée aussi | Refusé : « Ce film vient d'être loué ou modifié par quelqu'un d'autre… » |
| **Locations en base pour ce film** | 2 | 1 |

Les deux requêtes lisent `IsAvailable = true` avant que l'une des deux n'écrive, donc la vérification seule ne suffit pas. Avec `[Timestamp] RowVersion`, EF Core ajoute la version lue au `WHERE` de l'`UPDATE` : la seconde écriture ne modifie aucune ligne, EF lève `DbUpdateConcurrencyException`, et `RentalService` l'intercepte pour refuser la location.

## Ce qui n'a pas marché et comment je l'ai résolu

### `PendingModelChangesWarning` après le passage à `AddIdentity`

**Contexte :** pour gérer les comptes dans un `AccountController` MVC, j'ai remplacé `AddDefaultIdentity` par `AddIdentity`, afin de ne plus exposer les pages Razor par défaut (`/Identity/Account/Register` permettait de s'inscrire sans ville).

**Problème :** `dotnet ef database update` échouait, alors que je n'avais pas modifié les entités :

> `PendingModelChangesWarning: The model for context 'AppIdentityDbContext' has pending changes.`

**Cause :** `AddDefaultIdentity` fixe `Stores.MaxLengthForKeys` à 128, ce qui limite la longueur de certaines colonnes clés des tables `AspNet*`. `AddIdentity` ne le fait pas : le modèle ne correspondait donc plus à la migration `InitialIdentity`.

**Solution :** remettre cette valeur dans `Program.cs`, sans nouvelle migration :

**Vérification :** `dotnet ef migrations has-pending-model-changes --context AppIdentityDbContext` répond « No changes have been made to the model since the last migration. »

### Création du `Customer` à l'inscription

**Problème :** ma première version, `CustomerRepository.CreateCustomerForUser()`, ne compilait pas : elle utilisait `UserId` et `City`, qui n'existent pas dans `Customer`, et n'était pas déclarée dans `ICustomerRepository`. Elle appelait aussi `SaveChangesAsync` dans le repository, ce qui contredit la Q2.

**Solution :** la création passe par le service, `CustomerService.GetOrCreateForUserAsync(user)` (nom, email, abonnement Standard), qui enregistre aussi l'Id dans `ApplicationUser.CustomerId`. `UserId` a finalement été ajouté à `Customer`, avec une migration, pour éviter les doublons (voir Q8). La ville reste dans `ApplicationUser`.

