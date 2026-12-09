# Backlog

Everything left to build, roughly in priority order. Items leave once they're done. Things that are built and only need checking in game are under Needs Testing at the bottom.

1. **PvP.**
   - **Frontlines:** works on the Borderland Ruins (Secure). Onsal Hakair (Danshig Naadam) saves too, but its results carry no objective column (the slot is 0 for everyone). Capture Seal Rock (Seize), the Fields of Glory (Shatter) and Worqor Chirteh (Triumph) to name their objectives.
   - **Crystalline Conflict (ranked):** ranked matches are flagged, and tiers saved, as soon as the intro cards show ranks, so leaving early or a plugin reload keeps them (casual cards are all 0/0, ranked ones are at least 0/1) and listed under Crystalline Conflict (Ranked); tiers come from the intro cards (tier 0 unranked, 1 Bronze, 2 Silver, 3 Gold, then assumed 4 Platinum, 5 Diamond, 6 Crystal). Confirm Platinum and up against a match with those players, and check what Crystal shows instead of a number.
   - **Rival Wings:** Hidden Gorge results are read (ManeuversRecord: winner from the banner text, K/D/A, damage to PCs and to other, healing, ceruleum). Damage to PCs vs Other is assumed from the label order (offsets 17 and 18); confirm against an in-game results screen. A draw is saved as winner 0.
2. **Field op raid clears.** The Forked Tower is now marked cleared when its final boss (Magitaur or the Index) is seen dying, or when a reward tomestone or obol is obtained or capped (log messages 3599 and 3539, which carry the item ID). Untested in a live run; the next FT run should show the raid as cleared in the encounter list. The Bozja raids clear on any mettle gained inside the raid (log message 9635; the amount depends on resistance rank) or their final boss dying: the Diablo Armament in the Dalriada, Dawon in Castrum Lacus Litore. The Baldesion Arsenal clears when Proto Ozma dies. All untested live except the Dalriada, which was marked by hand.
3. **Grouping tab.**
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
9. **Player list job icon in field ops.** When the player list icon is set to Most Seen Job or Last Seen Job, it ignores jobs from field op events (CEs, FATEs, NMs) until the plugin reloads, even though the class breakdown counts them straight away. Update the icon live when someone joins an event with you, counting each job once per visit.

## Stretch Goals

- **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Completion Tags already hands out tags on a completion; what's left is threshold tags and ones that work without any setup.

## Needs Testing

- **PvP:** a Rival Wings match saved live (only match 1685 so far, backfilled from the probe log). Then remove the probe.
- **Castrum Lacus Litore:** does it give the Duties as Assigned status (2415)? Attendance uses it if so. The Dalriada does (confirmed 2026-12-09: you and all 20 nearby players had it); the raid status probe now writes raid-status-probe.log.
- **Forked Tower: Blood and Magic (Extreme):** read the Resurrection Restricted ID from the temporary Raid Probe log, then remove `RaidStatusProbe.cs`.
- **Pilgrim's Traverse save menu:** check its slot text can be read. If not, the menu is skipped rather than abandoning PT saves, and the log says so.
- **Deep dungeon duty settings:** the Specific Duty picker should list each deep dungeon once, and its settings should apply to every floor set and to the run page (Show Deaths now hides your deaths on the run too).
- **Deep dungeon completions:** only the final floor set (such as 191-200) counts as a completion. Earlier sets should show in the encounter list without the completed color and stay out of the Completed filter, and the run should only show as completed after the final set.
- **Times Seen per encounter:** walking out of range and back in during a duty, field op or PvP match should not raise a player's Total Times Seen; only their first sighting in each encounter counts.
- **Field op job counts:** a player's class breakdown should count each job once per field op visit in which they joined at least one CE, FATE or NM with you, plus once per field op raid. Jobs they only had while standing around don't count.
- **Field op raids in the encounter list:** the Forked Tower and the Baldesion Arsenal should list under Field Operation Raid, open straight to the raid, highlight only that row, and show Duty Completions on the player's duties.
