# Backlog

One list of everything left to do, roughly in priority order. Code TODOs are listed here too, with the file they live in.

1. **Expand how encounters work.**
   - Encounter-specific settings, built:
     - The Duties and High-End tabs are merged into one Duties tab. Overworld and Field Ops stay as they are, and Field Operation is left out of the duty type list because the Field Ops tab covers it.
     - Page layout: an explanation of which settings win, then Default Duty Settings, then a duty type combo. Picking a type shows Duty Type Settings and a specific duty combo, which shows Specific Duty Settings.
     - Every setting is layered (not markers). A layer inherits until it has its own value, like player settings, and an override is erased once it matches what it inherits.
     - Track Clears is hidden on high-end-only types and high-end duties, and its hover says high end duties always track clears.
     - Players added by a type's or duty's own default groups are tracked as coming from that type or duty.
   - Field operations (Eureka, Bozja, Occult Crescent), decided so far:
     - Settings live in the Field Ops tab and are shared by all three zones: toggles for Track CEs and Track Notorious Monsters, plus an Add Players pill: Never, Party, Events or Instance. FATEs are not tracked, because the game gives no way to tell who took part.
     - The pill applies at every level. Instance saves everyone in the instance and everyone at each event. Events saves only people present at a tracked event. Party saves only your party, for the visit and each event.
     - A visit is one entry (for example "South Horn") holding its players and its events (CEs, NMs and raids). Clicking an event shows who was present. Each CE (raids included) and NM gets its own default tag once you've been in it, shown as the event's pill and listed under Field Ops in the Tags tab.
     - Field op raids are Castrum Lacus Litore, the Dalriada, the Forked Tower: Blood, the Forked Tower: Magic and its Extreme version, all recognised as the game's raid events, plus Delubrum Reginae and its savage version, which are their own duties. Raids show in their visit's events and also as their own rows under Field Operation Raid in Duties.
     - In game: Bozja CE attendance is exact from the Duties as Assigned status (2415). NM attendance is a guess (inside the FATE circle).
   - Still to test in game:
     - Other players' job changes, saved on both the visit and the event.
     - Several job pills on one row, and the Markers column moving over to make room.
     - Occult CEs (counted within 50y) and Forked Tower (everyone visible counts).
     - Whether Castrum Lacus Litore and the Dalriada give the Duties as Assigned status.
     - Death counts at events, and turning Track Deaths off.
     - Raid rows under Field Operation Raid in Duties, and opening a run there goes to its event page.
     - Each raid run counts once. If detection drops for a moment mid-raid (a death, a wipe), one run would be saved as two.
   - Detect the Baldesion Arsenal. It has no event or territory of its own in the game data, so it needs another signal (a status, its map area, or the portal in).
2. **Grouping tab.**
3. **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings.
4. **Overworld tracking.** Make the overworld matter: maps and breakdowns. Undecided whether it stays part of encounters or splits off entirely.
5. **Played-with stats on character pages.** The Players tab is meant to be the stats page for who you play with most on each character. Only a first pass exists (`PlayerPlayedWithComponent.cs`): a top 5/10/25/50 list ranked by duty runs together, where clicking a name opens that player.
   - Columns worth having: runs together, clears together, high-end runs, time spent together, last run together, and the jobs they played with you. Sort by any of them.
   - Filters: High End or Regular, duty type, a single duty, and a time range.
   - Opening a row shows the duties you ran together on this character, without leaving the page, plus a way through to the player.
   - An all-characters view next to the per-character one.
   - Hide or label deleted players instead of showing "Player 123".
   - Refresh while the page is open, not only when it reloads.
   - Decide whether "Show top" stays a picker, becomes a number input, or turns into a scrolling list of everyone.
6. **Faster, leaner player loading.** A refactor once the features are done, so the plugin is as fast and light on memory as possible. The player cache holds more than it needs, and anything stale is fixed by reloading every player (`PlayerDataService.RefreshAllPlayers`).
   - Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
   - Players hold tag ids, not full `Tag` copies. Screens look tags up in `TagService`, so renaming, recolouring or hiding a tag needs no player reload.
   - Deleting a tag removes its id from cached players (today it stays until the next full reload).
   - Everything else (encounters, history, notes) loads when a player is opened, as `PlayerViewMapper` already does for most of it.
   - Remove the full reloads from tag, group and player-default saves once nothing depends on them.
   - `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.
7. **Seasonal event duty type.** Waits until an event with matched instanced duties comes back (the Valentione's Ceremony already has its own game category).
8. **PvP.** What it should track is still to be decided.
9. **Treasure dungeons.** No clears for now. They have their own things worth tracking, but not their own tab; what exactly is still to be decided.
10. **Deep dungeons.** Richer tracking beyond clears; what exactly is still to be decided.
