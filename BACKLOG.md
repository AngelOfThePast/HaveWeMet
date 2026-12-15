# Backlog

Everything left to build, roughly in priority order. Items leave once they're done. Things that are built and only need checking in game are under Needs Testing at the bottom.

Release comes once treasure dungeons (and, if it's ready in time, overworld tracking) are tracked: tracking has to be in place before launch, while display features (like played-with stats) can follow.

1. **Treasure dungeons.** No completions for now. They have their own things worth tracking, but not their own tab; what exactly is still to be decided.
2. **Rival Wings checks.** Damage to PCs vs Other is assumed from the label order; confirm it against a results screen. A draw is saved as winner 0; check it if one happens.
3. **Overworld tracking.**
   - **S ranks inside trains:** an S rank can be a mark on a hunt train, but a train is never part of an S rank. Today an S rank killed during a train only gets its own S rank event and isn't on the train's route. Work out how the two link after riding a train.
   - **Trains survive a plugin reload:** resume a train within its 8 minute quiet window instead of saving it early.
   - **Train route on the map:** draw the route between the marks on the Map Info tab.
   - **FATEs:** Settings > Overworld > FATEs (Encounters, default Known Players, Show in Encounters, off, and Default Groups) saves nothing yet. A FATE you joined together should be remembered like a hunt, under Fates on player pages. Add Fates to the Overworld dropdown once they save.
   - **RP limits** beyond Housing wards only.
   - **Fishing:** an overworld event for fishing together at the same spot (such as camping a big fish window). Probably detected as you and nearby players fishing at the same fishing hole. Mining and botany won't be tracked.
   - **What counts as overworld:** Cosmic Exploration and the Firmament are overworld zones, and so is the Gold Saucer itself. The Diadem should behave like a field op on Instance tracking instead of its own Diadem duty category.
   - **Passersby rework (interactions and a time lapse):** keep far less and make what's kept matter. Decided: Add Interactions to the Overworld dropdown once they save.
     - **Nearby:** only people you know are saved for being near you, within a distance setting (5y, 10y, 20y; default 10y). "Know" means anyone already in the database for now.
     - **Interactions skip that filter:** a stranger who interacts with you is saved. Emotes either way (aimed at you, or from you at them) are a setting, on by default, saved with what the emote was. Read them from the emote chat lines through their player links, not by name.
     - **Each interaction is saved on its own** with its time, place and kind. A person met in a visit counts once towards Times Seen; the visit is the encounter and the interactions are what happened in it.
     - **Areas setting:** a pill slider of None, Residences, Cities, All, replacing Zones and Save cities.
     - **Clean-up:** keep the setting that deletes empty visits. Hunts still take over their riders' meetings, but never their interactions.
     - **Time lapse (leaning):** save a point only when something happens: one per known person per visit, one per interaction, and your own path as one packed list on the visit. A slider on the visit map scrubs from arriving to leaving. Nobody else's movement is tracked.
     Still open:
     - **Once per area:** confirm the per-visit point against the time lapse.
     - **/say and tells:** a setting if added. Tells only count when the sender is in your zone and within range. Leaning towards saving that you talked, never the text.
     - **Targeting:** not sold yet. If added, a setting that only counts people you examine.
     - **The "know" setting:** whether to narrow it (lists, notes, tags).
4. **Played-with stats on character pages.** Grow the Players tab's top list into the stats page for who you play with most on each character.
   - Columns worth having: runs together, completions together, high-end runs, time spent together, last run together, and the jobs they played with you. Sort by any of them.
   - Filters: High End or Regular, duty type, a single duty, and a time range.
   - Opening a row shows the duties you ran together on this character, without leaving the page, plus a way through to the player.
   - An all-characters view next to the per-character one.
   - Hide or label deleted players instead of showing "Player 123".
   - Refresh while the page is open, not only when it reloads.
   - Decide whether "Show top" stays a picker, becomes a number input, or turns into a scrolling list of everyone.
5. **Faster, leaner player loading.** A refactor once the features are done. The player cache holds more than it needs, and anything stale is fixed by reloading every player (`PlayerDataService.RefreshAllPlayers`).
   - Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
   - Players hold tag ids, not full `Tag` copies, so renaming, recolouring or hiding a tag needs no player reload.
   - Deleting a tag removes its id from cached players.
   - Everything else (encounters, history, notes) loads when a player is opened.
   - Remove the full reloads from tag, group and player-default saves once nothing depends on them.
   - `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.
6. **Seasonal event duty type.** Waits until an event with matched instanced duties comes back.
7. **Hunt bill portraits.** Twelve batches, one per expansion for A ranks and one for S ranks (SS ranks go with their S ranks); see HUNT_PORTRAITS.md. Mention AI-made art in the AI disclosure. Left:
   - ARR A ranks, ARR S ranks
   - HW A ranks, HW S ranks
   - SB A ranks, SB S ranks
   - ShB A ranks, ShB S ranks
   - EW A ranks, EW S ranks
   - DT S ranks

## Before Release

- **Strip nameplates and alerts.** HWM is lazy player memory: nothing pushed at you in the moment. Drop their columns in a migration.
- **Remove the probes** (PvP and raid status) and the dead "Entering X()" log lines.
- **Work on non-English clients.** Duty types are recognized by English words in duty names ("(Extreme)", "(Savage)", "Delubrum Reginae"), so 97 or 98 duties get the wrong type in Japanese, French and German. Deep dungeon floor sets are read from names like "(Floors 1-10)", which fails for all 50 in Japanese, 30 in French and 15 in German. Not being worked on now, since other languages can't be tested here. Plain game IDs cover only part of it: Delubrum Reginae (territory use 52 and 53) and deep dungeon floor sets (place name plus content ID order) work, Savage raids need a list of `ContentUICategory` IDs that grows every expansion, and nothing marks older Extreme trials. Handle with care.
- **Translations.** On hold for the same reason. `TRANSLATION.md` lists all player-facing text with its meaning and official FF14 match. Once the wording settles: move the hardcoded text into `Language.resx`, fix the glued-together sentences, then translate Japanese, French and German first and have a native player check each.
- **Remove unused strings** and PlayerTrack's leftover XML docs.
- **Leave PlayerTrack behind:** drop `LegacyDataImporter` and the other PlayerTrack items; HWM won't import PlayerTrack data.
- **Squash every migration into one,** as the last step after all other schema changes. Mark it as applied in your own data.db first.
- **README finishing touches** (screenshots with names hidden, install steps, anything tracked since the rewrite), and the **AI disclosure** block (your own words).

## Stretch Goals

- **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Completion Tags already hands out tags on a completion; what's left is threshold tags and ones that work without any setup.

## Needs Testing

- **List hiding:** Settings > List > Hide Players Seen Only In (content types, then Hunts, Fates, Interactions and Passersby; Fates and Interactions hide nobody until they are tracked) and Hide Players Seen Fewer Than (Off, 2, 3, 5, 10, 25). Once set, a filter button beside the player list dropdown turns hiding off and on for the session. Current Party and Party Finder listings never hide anyone.
- **Match Icons to Seen Lists:** Settings > List. When on, the Recently Seen list swaps most seen job and duty type icons for last seen ones, and the Most Seen list swaps last seen icons for most seen ones. Custom icons and other lists stay as set.
- **Player sort:** Settings > List > Sort Players (A to Z, Recently seen, Most seen; default A to Z) orders the list within each group. Recently Seen and Most Seen keep their own order; Recent Players to Keep is gone. Players moving while they update (last seen, times seen) should never show twice or go missing.
- **Player list pages:** Settings > Players per Page (100, 200, 300, 500, 1000, All; default 200). With more players than one page, the list ends in a pager: first, previous, a page number dropdown, next, last. Changing filter or search goes back to page 1, and opening a player from elsewhere jumps to their page.
- **List dropdowns:** Encounters runs All, By Duty Type, Cleared, Solo (High End and Hunts are gone, and so is the Hunts Show in Encounters setting). Overworld runs All (every location, A train and S rank, newest first), Sessions (the old list), S Ranks, A Trains and Locations; opening a hunt keeps you in Overworld.
- **Player list filters:** the dropdown runs All Players, Current Party (only while in a party), Recently Seen (everyone, near you first, then newest first), Most Seen (everyone by times seen), each hidden when Sort Players already sorts that way, Players by Content Type (a content type, then All duties or one duty), Players by Social List (All social lists, or one kind), then Players by Group (All groups first) and Players by Tag (your own tags only, All tags first), each only when someone has one. Opening the Party Finder "Have we met?" list shows a Party Finder listing button instead of the dropdown; clicking it goes back.
- **Reload during a save:** unloading now waits up to 3 seconds for a running player save before the database closes. Reloading the plugin near other players should leave no "Failed to update player with" or ObjectDisposedException lines in dalamud.log.
- **Passersby:** Settings > Overworld > Passersby is off until Track Passersby is on, under a warning that Hide overworld warning removes. Rows: Encounters (None, Social Lists, Known Players, All; default Known Players, All asks first with a 10 second OK), Meeting distance (10y to 50y or Unbounded, default 10y), Zones (All Zones, All but Cities, Housing wards only; default All Zones; inns count as their city), Save empty zones (off: a visit nobody was saved in is deleted when you leave it), Counts towards Times Seen (None, Separate, Combined, Both; default None), Default Groups. Check the row lines sit right: a line under Encounters, none between Meeting distance and Zones. Check friends and free company mates are saved under Social Lists. Each location starts a visit (`[Visits]` lines in the log): stepping into an inn or house continues it with indoor meetings placed at the door, queuing out and back continues it, changing worlds or wards starts a new one, logging out ends it. The Overworld side rail view lists login sessions; a session opens to Areas (character, duration, hunt train, S rank and SS rank counts with zeros hidden, and a Timeline newest first, Timeline oldest first or By zone table broken up by server) and Players tabs. A visit opens to a date, area and [server] pill and a map that fills the window (scroll to zoom up to 40x, drag to pan; dots show name icons and the time; zones with more than one map, like Eulmore and housing subdivisions, get a map picker on the right of the footer). Areas have default tags with their region's Teleport emblem, or their own Teleport row icon for Old Sharlayan, Labyrinthos, Garlemald, the Crystarium, Eulmore, Solution Nine and Heritage Found. Emblems were checked against the game on 2026-12-11: a place gets its Teleport tab icon, its own row icon when that isn't the aetheryte, and the crystal only in the crystal tab; residences take their city's. Data > Delete Records > encounters has the black Delete passerby data button (10 second OK), which removes every zone visit and every player only met in passing.
- **Hunt trains:** ride a train with Track Hunts on A Trains or Both. The log has `[HuntTrain]` lines: watching starts when an A rank is damaged, each mark logs how many players were nearby, and the end logs its reason (8 minutes without a mark, 3 minutes in a city, changing worlds, entering a duty, or 5 tyft shouts and the party disbanding together; logging out doesn't end it). The train should be named by expansion (ARR, HW, SB, ShB, EW, DT, or Combo Train) with the red hunt pill, in the session timeline, and under the Overworld dropdown (All, A Trains or S Ranks; no longer in Encounters). It opens to three tabs. Map Info: the zone map with each mark's hunt icon and kill order number, its wanted posters stamped in corner slots near their marks without covering any marker (zooming with the map), and Previous hunt, zone picker and Next hunt in route order. Train: the Conductor tag (one conductor, 6+ map-link shouts) or Co-conductor tag (several) with their names and icons, every bill in kill order at 90% size, and the route table (Date, Hunt pill, Location, Coordinates). Hunters: the encounter info and everyone at 4 or more marks. Hunts > Encounters (None, Party, Known Players, All; default Known Players) picks who is saved; conductors are always saved, with their job when seen near a mark. Hovering a hunt pill or bill shows its rank description with the expansion's hunt group (the Grand Companies, Clan Centurio, Clan Nutsy, the Guildship, the Dawn Hunt). Hunts > Default Groups puts them in groups as "Hunts default". Check the 50-yalm rider radius isn't too tight for big trains, and how bills settle on maps with three or four marks.
- **S ranks:** with Track Hunts on S Ranks or Both, fighting an S rank saves it as its own event named after it (such as Narrow-rift), even during a train. It ends 20 seconds after the S rank dies, unless the SS minion message comes (`SS rank minions appeared` in the log); then the minions and the SS join it, the name becomes "S rank and SS rank", and it ends the moment the SS dies. S rank pages have Map Info and Hunters, plus an S Rank tab with the bills only when a bill can't fit on the map. On player pages, The Hunt holds Hunt Trains and S Ranks rows, each opening to a list with each hunt's pill and no Duration or Classes. Hunts count as The Hunt for the duty type icon, and hunt jobs only pick the job icon when the player has no duty jobs, like field op jobs.
- **NM and CE rejoin:** stepping out of an NM or CE circle and back in within 15 minutes, in the same instance, should keep one event instead of two. Leaving the instance, merging the visit or killing the NM should still start a new event. NMs should be saved as cleared once their monster dies.
- **Party Finder:** the message, tags, leader PF icon, condition icons and the button on alliance listings all work. Still to check: the listing is forgotten after a different duty, a disband or leaving the party (10 seconds alone, loading screens don't count); a PvP match with a listing gets the Party Finder tab; JEDF shows on a run saved from now on; whether your own listing clears after it fills or is cancelled (`OwnListingId`); and which duty IDs deep dungeon and field op listings use. The log has a `[PartyFinder]` line for each listing joined and saved.
- **Merging field op visits:** merging a finished visit worked live. Still to check: "Merge with Previous Visit" on the visit you're still inside, which should keep recording into the older visit, keep every event and player, add up deaths, and count each player once in Times Seen.
- **Player list job icon in field ops:** with the list icon on Most Seen Job or Last Seen Job, a player who joins a CE, FATE or NM with you should get their field op job counted straight away (once per job per visit) and the icon should update without a reload.
- **Field op raid clears:** the Forked Tower (final boss death, or a tomestone or obol reward) should mark the raid cleared on its own. Castrum Lacus Litore and the Baldesion Arsenal already did live; the Dalriada uses the same mettle and boss signals.
- **Soup marker:** marking support worked live both ways (support joining your run, and joining as support yourself). Still to check: right-clicking a player on the raid page should let you add or remove it.
- **Rival Wings:** one match saved live (1685, backfilled from the probe log); save another live, then remove the PvP probe.
- **Forked Tower: Blood and Magic (Extreme):** read the Resurrection Restricted ID from the temporary Raid Probe log, then remove `RaidStatusProbe.cs`.
- **Deep dungeon completions:** only the final floor set (such as 191-200) counts as a completion. Earlier sets should show in the encounter list without the completed color and stay out of the Completed filter, and the run should only show as completed after the final set.
- **Field op raids in the encounter list:** confirmed for the Bozja raids, the Baldesion Arsenal and the Forked Tower: Magic; check the Forked Tower: Blood opens straight to its raid too.
