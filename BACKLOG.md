# Backlog

One list of everything left to do, roughly in priority order. Code TODOs are listed here too, with the file they live in.

1. **Expand how encounters work.**
   - Encounter-specific settings, built:
     - The Duties and High-End tabs are merged into one Duties tab. Overworld and Field Ops stay as they are, and Field Operation is left out of the duty type list because the Field Ops tab covers it.
     - Page layout: an explanation of which settings win, then Default Duty Settings, then a duty type combo. Picking a type shows Duty Type Settings and a specific duty combo, which shows Specific Duty Settings.
     - Every setting is layered (not markers). A layer inherits until it has its own value, like player settings, and an override is erased once it matches what it inherits.
     - Clears and deaths are always recorded; Show Clears and Show Deaths only decide whether they show. Show Clears is hidden on high-end-only types and high-end duties (they always show clears), and both are left out where a duty type has no clears or no deaths.
     - Players added by a type's or duty's own default groups are tracked as coming from that type or duty.
     - Field Operation Raid's specific duties list the raids (BA, CLL, Dalriada, FTB, FTM, FTMEX) in release order with DR and DR Savage. A raid's settings decide whether its runs and players are saved, its default groups and Show Deaths on its event page.
     - Clear settings: Use Clear Settings shows Cleared Groups, Cleared Tags, Cleared Duty Color, Cleared Duty Icon, Cleared Player Color and Cleared Player Icons, all layered. Groups, tags, player color and icons are given once to everyone in the encounter on a clear (or Mark as cleared) and are not taken back. Duty color and icon apply to past clears too.
     - Each card has Restore Default Settings for just that card, and the Duties tab footer has Restore All Duty Settings to Default.
   - Field operations (Eureka, Bozja, Occult Crescent), decided so far:
     - Settings live in the Field Ops tab and are shared by all three zones: toggles for Track CEs and Track Notorious Monsters, plus an Add Players pill: Never, Party, Events or Instance. FATEs are not tracked, because the game gives no way to tell who took part.
     - The pill applies at every level. Instance saves everyone in the instance and everyone at each event. Events saves only people present at a tracked event. Party saves only your party, for the visit and each event.
     - A visit is one entry (for example "South Horn") holding its players and its events (CEs, NMs and raids). Clicking an event shows who was present. Each CE (raids included) and NM gets its own default tag once you've been in it, shown as the event's pill and listed under Field Ops in the Tags tab.
     - Field op raids are Castrum Lacus Litore, the Dalriada, the Forked Tower: Blood, the Forked Tower: Magic and its Extreme version, all recognised as the game's raid events, plus Delubrum Reginae and its savage version, which are their own duties. Raids show in their visit's events and also as their own rows under Field Operation Raid in Duties.
     - In game: Bozja CE attendance is exact from the Duties as Assigned status (2415). NM attendance is a guess (inside the FATE circle). Occult CE attendance (within 50y) is confirmed correct.
   - Still to check in game (the game decides these, so the code can't settle them):
     - Whether Castrum Lacus Litore and the Dalriada give the Duties as Assigned status.
     - Whether Forked Tower (everyone visible counts) catches the right people.
   - To check on a first raid: each run should count once. A run is split in two if the game drops the raid event for a moment mid-raid (a death, a wipe). Never seen, since no raid has been recorded yet; resuming covers reloads and disconnects only. If it happens, reopen the raid's event when the same raid comes back within a short time.
   - Built, to check on a first run: the Baldesion Arsenal is detected in Hydatos when you have Hoofing It (1778) or Eureka Resurrection Restricted (1755), and attendance is anyone with either. Forked Tower attendance is anyone with Hoofing It (seen on everyone inside FTM). The Resurrection Restricted ID in FT Blood and Magic (Extreme) is still to read from the temporary Raid Probe log, which should then be removed.
2. **Grouping tab.**
3. **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Cleared Tags in the clear settings already hands out tags on a clear; what's left is threshold tags and ones that work without any setup.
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
10. **Deep dungeons.** Built:
    - A run is one encounter titled with the deep dungeon's name, and each floor set is an event in it, like a Bozja visit. Runs hold together across sittings through a saves table (party, jobs, poms and last cleared set), matched on entry with poms allowed to be up to 2 short.
    - The run page has Run and Floor Sets tabs, with Started, Last Played or Completed, Duration (the floor sets added up), Floor Reached and a Status tag (Ongoing, Floor Wipe, Cleared, Abandoned). The encounter list shows one row per floor set, which opens its run.
    - Leaving a set before clearing it is a floor wipe. PotD 1-100 and the first 30 floors of the others can be continued; past that the save ends.
    - The save menu at each NPC (PotD, HoH, EO, PT) abandons runs whose save is gone, and deleting a save abandons its run when Yes is pressed.
    - Floor sets can be deleted from the encounter list or the run page; deleting the only one deletes the run. Runs are deleted from a player's Duties tab.
    Still to check in game: PT's save menu slot text. If it can't be read, the menu is skipped rather than abandoning PT saves, and the log says so.
    Still to do: the duty settings picker lists each floor set rather than the deep dungeon.
11. **Resuming after a reload or disconnect.** Built and tested: reloading the plugin, logging out and back in, or disconnecting inside a duty resumes the same encounter (and reopens its open event or floor set) when nothing came in between and it ended under an hour ago. Logging out no longer marks First to leave or a floor wipe.
