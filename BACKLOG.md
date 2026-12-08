# Backlog

Everything left to build, roughly in priority order. Items leave once they're done. Things that are built and only need checking in game are under Needs Testing at the bottom.

1. **PvP.** A match works like a duty: it starts on entry and pulls in the players, and the results screen fills in the outcome, scores and each player's stats (such as kills, deaths and assists). Enemies are saved too, kept apart from your team. Each player's page shows three average scores (kills/deaths/assists in every mode, though Rival Wings may get its own) across your matches with them: overall, when they were on your team, and when they were on the enemy team. Covers Crystalline Conflict (ranked kept apart from casual), Frontlines and Rival Wings. PvP is out of the Duties tab and has its own: Default PvP Settings (Add Players: Never, Party, Team or Match; Show K/D/A; Show Match Result, which also shows the team scores; Show Match Statistics; Default Groups), with layered Mode Settings for Crystalline Conflict, Frontlines and Rival Wings. Matches already follow Never versus the rest and the default groups; Party, Team and Match all save everyone seen until match tracking tells the teams apart. A match shows a Win or Lose tag at the end of its row. The match page shows damage dealt, damage taken, HP restored and the map's own objective (row offset 15) as columns beside K/D/A, each a Sort By choice, under Show Match Statistics. The objective only shows on maps whose name for it is known (PvpStats.ObjectiveNames): the Borderland Ruins (Secure) is Occupations. Crystalline Conflict is read too (MKSRecord): Astra and Umbra with their emblems, team progress as the score, and Time on Crystal as the objective; ranked tiers are not read yet. Still to capture: Seal Rock (Seize), the Fields of Glory (Shatter), Onsal Hakair (Danshig Naadam) and Worqor Chirteh (Triumph), a ranked Crystalline Conflict match, then Rival Wings (Hidden Gorge). The results screen sends its own column headings after the rows, which may name each map's objective without a capture. First step: look at the results screen in game to see what can be read.
2. **Grouping tab.**
3. **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Completion Tags already hands out tags on a completion; what's left is threshold tags and ones that work without any setup.
4. **Overworld tracking.** Make the overworld matter: maps and breakdowns. Undecided whether it stays part of encounters or splits off entirely.
5. **Played-with stats on character pages.** The Players tab is meant to be the stats page for who you play with most on each character. Only a first pass exists (`PlayerPlayedWithComponent.cs`): a top 5/10/25/50 list ranked by duty runs together, where clicking a name opens that player.
   - Columns worth having: runs together, completions together, high-end runs, time spent together, last run together, and the jobs they played with you. Sort by any of them.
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
8. **Treasure dungeons.** No completions for now. They have their own things worth tracking, but not their own tab; what exactly is still to be decided.

## Needs Testing

- **PvP match page:** after a Frontlines match, the results screen should save each player's team and K/D/A (log line "[PvP] Saved Frontlines results"), and the match page should show Your Team, Your K/D/A, the Teams box with the winner first, and players grouped by team. With Show Match Statistics on, it should also show Damage Dealt, Damage Taken, HP Restored and Occupations columns that sort; off hides them. Still to see: a live Crystalline Conflict save (log line "[PvP] Saved Crystalline Conflict results"), the Astra and Umbra emblems on the match page, and a Rival Wings match. Then remove the probe.
- **Castrum Lacus Litore and the Dalriada:** do they give the Duties as Assigned status (2415)? Attendance uses it if so.
- **Forked Tower: Blood and Magic (Extreme):** read the Resurrection Restricted ID from the temporary Raid Probe log, then remove `RaidStatusProbe.cs`.
- **Pilgrim's Traverse save menu:** check its slot text can be read. If not, the menu is skipped rather than abandoning PT saves, and the log says so.
- **Deep dungeon duty settings:** the Specific Duty picker should list each deep dungeon once, and its settings should apply to every floor set and to the run page (Show Deaths now hides your deaths on the run too).
- **Deep dungeon completions:** only the final floor set (such as 191-200) counts as a completion. Earlier sets should show in the encounter list without the completed color and stay out of the Completed filter, and the run should only show as completed after the final set.
