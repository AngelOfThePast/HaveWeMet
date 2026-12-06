# Backlog

## Faster, leaner player loading

The player cache holds more than it needs, and anything stale is fixed by reloading every player from the database (`PlayerDataService.RefreshAllPlayers`).

- Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
- Players hold tag ids, not full `Tag` copies. Screens look tags up in `TagService`, so renaming, recolouring or hiding a tag needs no player reload.
- Deleting a tag removes its id from cached players (today it stays until the next full reload).
- Everything else (encounters, history, notes) loads when a player is opened, as `PlayerViewMapper` already does for most of it.
- Remove the full reloads from tag, group and player-default saves once nothing depends on them.
- `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.

## Field operations

Field ops (Eureka, Bozja, Occult Crescent) need their own pass before they get a proper duty type.

- Decide what counts as an encounter in a field op: the whole instance, or only the people near you, in your party or in the same CE/FATE.
- Split field ops from field op raids (Baldesion Arsenal, Delubrum Reginae and its savage version, Dalriada, Forked Tower). The game files both under field ops, so this needs a hand-kept list.
- Decide how field op raids show on the player page and in the encounter list.
