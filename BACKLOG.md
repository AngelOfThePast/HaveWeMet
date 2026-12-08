# Backlog

Everything left to build, roughly in priority order. Items leave once they're done. Things that are built and only need checking in game are under Needs Testing at the bottom.

1. **PvP.**
   - **Frontlines:** works on the Borderland Ruins (Secure). Capture Seal Rock (Seize), the Fields of Glory (Shatter), Onsal Hakair (Danshig Naadam) and Worqor Chirteh (Triumph) to name their objectives.
   - **Crystalline Conflict:** casual works; a live save is still to be seen (Needs Testing).
   - **Crystalline Conflict (ranked):** capture a match to read tiers, kept apart from casual.
   - **Rival Wings:** capture Hidden Gorge; nothing is read yet.
   - **All modes:** per-player average K/D/A on player pages (overall, with you, against you).
2. **Field op raid clears.** Field op raids (the Forked Tower, the Baldesion Arsenal and so on) are never marked cleared on their own, because the game's engagement data only gives its phase (inactive, register, warmup, battle), not whether it was won. For now a raid can be marked cleared by hand from the encounter list or the player's duties. Next FT run: add a temporary probe that logs chat messages, result windows and statuses as the raid ends, then detect clears from what it finds. The Forked Tower: Magic run (event 26) is still saved as not cleared.
3. **Grouping tab.**
4. **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Completion Tags already hands out tags on a completion; what's left is threshold tags and ones that work without any setup.
5. **Overworld tracking.** Make the overworld matter: maps and breakdowns. Undecided whether it stays part of encounters or splits off entirely.
6. **Played-with stats on character pages.** The Players tab is meant to be the stats page for who you play with most on each character. Only a first pass exists (`PlayerPlayedWithComponent.cs`): a top 5/10/25/50 list ranked by duty runs together, where clicking a name opens that player.
   - Columns worth having: runs together, completions together, high-end runs, time spent together, last run together, and the jobs they played with you. Sort by any of them.
   - Filters: High End or Regular, duty type, a single duty, and a time range.
   - Opening a row shows the duties you ran together on this character, without leaving the page, plus a way through to the player.
   - An all-characters view next to the per-character one.
   - Hide or label deleted players instead of showing "Player 123".
   - Refresh while the page is open, not only when it reloads.
   - Decide whether "Show top" stays a picker, becomes a number input, or turns into a scrolling list of everyone.
7. **Faster, leaner player loading.** A refactor once the features are done, so the plugin is as fast and light on memory as possible. The player cache holds more than it needs, and anything stale is fixed by reloading every player (`PlayerDataService.RefreshAllPlayers`).
   - Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
   - Players hold tag ids, not full `Tag` copies. Screens look tags up in `TagService`, so renaming, recolouring or hiding a tag needs no player reload.
   - Deleting a tag removes its id from cached players (today it stays until the next full reload).
   - Everything else (encounters, history, notes) loads when a player is opened, as `PlayerViewMapper` already does for most of it.
   - Remove the full reloads from tag, group and player-default saves once nothing depends on them.
   - `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.
8. **Seasonal event duty type.** Waits until an event with matched instanced duties comes back (the Valentione's Ceremony already has its own game category).
9. **Treasure dungeons.** No completions for now. They have their own things worth tracking, but not their own tab; what exactly is still to be decided.
10. **Live field op job icons.** Jobs used in field op events (one per job per visit) feed the class breakdown right away, but the most-seen and last-seen job icons only pick them up after a plugin reload. Record them live when a player joins an event, once per job per visit.
11. **Crucible duty descriptions.** The Board of the Unbroken and Master's Board duty tags describe themselves as "●XBM: ...", the game's internal name for that content type. Decide whether to call it "Crucible" instead.

## Needs Testing

- **PvP:** a Crystalline Conflict match saved live (log line "[PvP] Saved Crystalline Conflict results"), since the one so far was filled in by hand, then a Rival Wings match. Then remove the probe.
- **Castrum Lacus Litore and the Dalriada:** do they give the Duties as Assigned status (2415)? Attendance uses it if so.
- **Forked Tower: Blood and Magic (Extreme):** read the Resurrection Restricted ID from the temporary Raid Probe log, then remove `RaidStatusProbe.cs`.
- **Pilgrim's Traverse save menu:** check its slot text can be read. If not, the menu is skipped rather than abandoning PT saves, and the log says so.
- **Deep dungeon duty settings:** the Specific Duty picker should list each deep dungeon once, and its settings should apply to every floor set and to the run page (Show Deaths now hides your deaths on the run too).
- **Deep dungeon completions:** only the final floor set (such as 191-200) counts as a completion. Earlier sets should show in the encounter list without the completed color and stay out of the Completed filter, and the run should only show as completed after the final set.
- **Times Seen per encounter:** walking out of range and back in during a duty, field op or PvP match should not raise a player's Total Times Seen; only their first sighting in each encounter counts.
- **Field op job counts:** a player's class breakdown should count each job once per field op visit in which they joined at least one CE, FATE or NM with you, plus once per field op raid. Jobs they only had while standing around don't count.
- **Field op raids in the encounter list:** the Forked Tower and the Baldesion Arsenal should list under Field Operation Raid, open straight to the raid, highlight only that row, and show Duty Completions on the player's duties.
