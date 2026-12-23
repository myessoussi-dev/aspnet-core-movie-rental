# ADR 0001 – Louer un film sur deux bases de données

- **Statut :** accepté
- **Date :** 2026-12-23

## Contexte

Louer un film demande deux écritures dans deux bases SQL Server :

- `CinemaDb` : `Movie.IsAvailable` passe à `false` ;
- `RentalDb` : une ligne est ajoutée dans `rental.Rentals`.

Chaque `DbContext` a sa propre connexion et sa propre transaction. L'opération n'est donc pas atomique : la première écriture peut être validée et la seconde échouer. De plus, deux clients peuvent louer le même film en même temps.

## Décision

`RentalService` applique trois règles :

1. **Réserver le film d'abord**, puis enregistrer la location.
2. **Concurrence optimiste :** `Movie.Version` (`rowversion`) est ajoutée au `WHERE` de l'`UPDATE`. Si le film a changé entre-temps, EF Core lève `DbUpdateConcurrencyException` et la location est refusée.
3. **Compensation :** si la seconde écriture échoue, le film est remis disponible par un `UPDATE` direct.

L'ordre est choisi pour le pire cas. Si l'application s'arrête entre les deux écritures, le film est bloqué à tort, mais il n'est jamais loué deux fois. Une ligne bloquée se corrige à la main ; un film promis à deux clients, non.

## Alternatives écartées

| Alternative | Raison |
|---|---|
| Enregistrer la location d'abord | Deux clients pourraient avoir chacun une location avant que l'un des deux n'échoue sur le film |
| Transaction distribuée (`TransactionScope`, MSDTC) | Couple les deux bases, et MSDTC n'est pas disponible pour une application .NET sous Linux |
| Verrou pessimiste (`UPDLOCK`) | Bloque les autres requêtes, et ne règle pas l'échec de la seconde écriture |
| Une seule base | Le plus simple et le plus sûr, mais le TP impose deux bases |
| Outbox et traitement asynchrone | Résiste à un arrêt de l'application, mais trop lourd pour ce projet |

## Conséquences

- Un film ne peut pas être loué deux fois, même par des requêtes simultanées.
- Un échec de la seconde écriture est réparé automatiquement.
- **Limite :** si l'application s'arrête entre les deux écritures, ou si la compensation échoue, le film reste bloqué sans location. Seul l'échec de la compensation est journalisé (niveau `Critical`).
- `Edit` et `Delete` doivent aussi gérer `DbUpdateConcurrencyException`.
- Si les arrêts brutaux deviennent un vrai problème, passer au pattern outbox.
