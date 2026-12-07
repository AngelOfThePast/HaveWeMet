# Backlog

One list of everything left to do, roughly in priority order. Code TODOs are listed here too, with the file they live in.

1. **Group and tag players from an encounter.** Right-click a player in an encounter's party list to open them or add groups and tags (shared with the player list's right-click menu in `PlayerAssignMenus.cs`).
   - Done: right-click menu, Groups and Tags rows with Save in the party's Player Settings tab, and each player keeps their own leave time.
   - Done: encounter markers, assignable by hand from the right-click menu. "Left early" goes on anyone who left before the duty completed, and "First to leave" on the earliest leaver of a duty that never completed. They are default tags (Settings, Tags, Markers) shown after Deaths on the encounter page and after the job in duty lists.
   - Caveat: a disconnect looks the same as leaving, unless they come back before the duty completes.
2. **Played-with stats on character pages.** The Players tab is meant to be the stats page for who you play with most on each character. Only a first pass exists (`PlayerPlayedWithComponent.cs`): a top 5/10/25/50 list ranked by duty runs together, where clicking a name opens that player.
   - Columns worth having: runs together, clears together, high-end runs, time spent together, last run together, and the jobs they played with you. Sort by any of them.
   - Filters: High End or Regular, duty type, a single duty, and a time range.
   - Opening a row shows the duties you ran together on this character, without leaving the page, plus a way through to the player.
   - An all-characters view next to the per-character one.
   - Hide or label deleted players instead of showing "Player 123".
   - Refresh while the page is open, not only when it reloads.
   - Decide whether "Show top" stays a picker, becomes a number input, or turns into a scrolling list of everyone.
3. **Expand how encounters work.**
   - Encounter-specific settings.
   - Field operations (Eureka, Bozja, Occult Crescent): decide what counts as an encounter there, whether the whole instance or only the people near you, in your party or in the same CE/FATE.
   - Split field ops from field op raids (Baldesion Arsenal, Delubrum Reginae and its savage version, Dalriada, Forked Tower). The game files both under field ops, so this needs a hand-kept list (TODO in `DutyCategories.cs`).
   - Decide how field op raids show on the player page and in the encounter list.
4. **Grouping tab.**
5. **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings.
6. **Overworld tracking.** Make the overworld matter: maps and breakdowns. Undecided whether it stays part of encounters or splits off entirely.
7. **Faster, leaner player loading.** A refactor once the features are done, so the plugin is as fast and light on memory as possible. The player cache holds more than it needs, and anything stale is fixed by reloading every player (`PlayerDataService.RefreshAllPlayers`).
   - Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
   - Players hold tag ids, not full `Tag` copies. Screens look tags up in `TagService`, so renaming, recolouring or hiding a tag needs no player reload.
   - Deleting a tag removes its id from cached players (today it stays until the next full reload).
   - Everything else (encounters, history, notes) loads when a player is opened, as `PlayerViewMapper` already does for most of it.
   - Remove the full reloads from tag, group and player-default saves once nothing depends on them.
   - `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.
8. **Seasonal event duty type.** Waits until an event with matched instanced duties comes back (the Valentione's Ceremony already has its own game category).
