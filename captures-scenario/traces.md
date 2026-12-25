# III. Scénario : traces d'exécution

## 1. Anonyme ouvre le catalogue : OK

- [x] Liste affichée
- [x] Pas de lien « Mes locations »

```text
GET http://localhost:5199/Movie
200 http://localhost:5199/Movie
```

## 2. Anonyme tente /Rental/MesLocations : OK

- [x] 302 vers /Account/Login

```text
GET http://localhost:5199/Rental/MesLocations
302 http://localhost:5199/Rental/MesLocations -> http://localhost:5199/Account/Login?ReturnUrl=%2FRental%2FMesLocations
GET http://localhost:5199/Account/Login?ReturnUrl=%2FRental%2FMesLocations
200 http://localhost:5199/Account/Login?ReturnUrl=%2FRental%2FMesLocations
```

## 3. Inscription avec ville : OK

- [x] Utilisateur créé avec sa ville
- [x] Client créé et lié (même CustomerId)

```text
POST http://localhost:5199/Account/Register
302 http://localhost:5199/Account/Register -> http://localhost:5199/
GET http://localhost:5199/
200 http://localhost:5199/

Email|City|CustomerId|Role
-----|----|----------|----
client.scenario@example.com|Tunis|4|Customer

Id|Name|Email
--|----|-----
4|Client Scenario|client.scenario@example.com
```

## 4. Client loue un film disponible : OK

- [x] Location affichée
- [x] Location en base
- [x] Film passé de disponible à indisponible
- [x] Page du film : « Loué »

```text
POST http://localhost:5199/Rental/Louer/1
302 http://localhost:5199/Rental/Louer/1 -> http://localhost:5199/Rental/MesLocations
GET http://localhost:5199/Rental/MesLocations
200 http://localhost:5199/Rental/MesLocations

Avant : Id|Name|IsAvailable
--|----|-----------
1|Inception|1

Après : Id|Name|IsAvailable
--|----|-----------
1|Inception|0

Id|MovieId|CustomerId|Email|RentedAt
--|-------|----------|-----|--------
2|1|4|client.scenario@example.com|2026-12-25 22:00:56.5178663
```

## 5. Même client loue le même film : OK

- [x] Message métier
- [x] Aucune location ajoutée

```text
POST http://localhost:5199/Rental/Louer/1
302 http://localhost:5199/Rental/Louer/1 -> http://localhost:5199/Rental/MesLocations
GET http://localhost:5199/Rental/MesLocations
200 http://localhost:5199/Rental/MesLocations

Ce film n'est plus disponible à la location.

Id|MovieId|CustomerId|Email|RentedAt
--|-------|----------|-----|--------
2|1|4|client.scenario@example.com|2026-12-25 22:00:56.5178663
```

## 6. Client tente Genre/Create : OK

- [x] Accès refusé

```text
GET http://localhost:5199/Genre/Create
302 http://localhost:5199/Genre/Create -> http://localhost:5199/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate
GET http://localhost:5199/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate
200 http://localhost:5199/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate
```

## 7. Admin crée un genre : OK

- [x] Genre dans la liste
- [x] Genre en base

```text
POST http://localhost:5199/Genre/Create
302 http://localhost:5199/Genre/Create -> http://localhost:5199/Genre
GET http://localhost:5199/Genre
200 http://localhost:5199/Genre

Id|Name
--|----
5|Documentaire
```

## 8. Admin ouvre la liste des utilisateurs : OK

- [x] E-mails affichés
- [x] Ville affichée

```text
GET http://localhost:5199/UserManagement
200 http://localhost:5199/UserManagement

E-mail	Ville
admin@cinema.local	—
client.scenario@example.com	Tunis
```
