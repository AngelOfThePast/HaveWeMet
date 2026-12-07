# Backlog

One list of everything left to do, roughly in priority order. Code TODOs are listed here too, with the file they live in.

1. **Show yourself in an encounter's party.** The party list skips you, so an 8-player duty reads "Players (7)". Encounters store nothing about you yet, so record which of your characters was there and your job on new encounters; older encounters can show you without a job.
2. **Wipes and deaths in encounters.** The encounter page shows a hard-coded "Wipes: 0" (TODO in `EncounterPageComponent.cs`). Track wipes per encounter and deaths per player.
3. **Group and tag players from an encounter.** Build on the party display settings on the encounter page.
4. **Expand how encounters work.**
   - Encounter-specific settings.
   - Field operations (Eureka, Bozja, Occult Crescent): decide what counts as an encounter there, whether the whole instance or only the people near you, in your party or in the same CE/FATE.
   - Split field ops from field op raids (Baldesion Arsenal, Delubrum Reginae and its savage version, Dalriada, Forked Tower). The game files both under field ops, so this needs a hand-kept list (TODO in `DutyCategories.cs`).
   - Decide how field op raids show on the player page and in the encounter list.
5. **Grouping tab.**
6. **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings.
7. **Overworld tracking.** Make the overworld matter: maps and breakdowns. Undecided whether it stays part of encounters or splits off entirely.
8. **Faster, leaner player loading.** A refactor once the features are done, so the plugin is as fast and light on memory as possible. The player cache holds more than it needs, and anything stale is fixed by reloading every player (`PlayerDataService.RefreshAllPlayers`).
   - Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
   - Players hold tag ids, not full `Tag` copies. Screens look tags up in `TagService`, so renaming, recolouring or hiding a tag needs no player reload.
   - Deleting a tag removes its id from cached players (today it stays until the next full reload).
   - Everything else (encounters, history, notes) loads when a player is opened, as `PlayerViewMapper` already does for most of it.
   - Remove the full reloads from tag, group and player-default saves once nothing depends on them.
   - `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.
9. **Seasonal event duty type.** Waits until an event with matched instanced duties comes back (the Valentione's Ceremony already has its own game category).
