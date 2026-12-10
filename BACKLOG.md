# Backlog

Everything left to build, roughly in priority order. Items leave once they're done. Things that are built and only need checking in game are under Needs Testing at the bottom.

Release comes once treasure dungeons (and, if it's ready in time, overworld tracking) are tracked: tracking has to be in place before launch, while display features (like played-with stats) can follow.

1. **Treasure dungeons.** No completions for now. They have their own things worth tracking, but not their own tab; what exactly is still to be decided.
2. **PvP.**
   - **Frontlines:** works on the Borderland Ruins and Onsal Hakair. Capture Seal Rock (Seize) and the Fields of Glory (Shatter) to name their objectives. Worqor Chirteh (Triumph) works, with Claim Time as its objective.
   - **Crystalline Conflict (ranked):** ranked matches are flagged, and tiers saved, as soon as the intro cards show ranks, so leaving early or a plugin reload keeps them (casual cards are all 0/0, ranked ones are at least 0/1) and listed under Crystalline Conflict (Ranked); tiers come from the intro cards (0 unranked, 1 Bronze, 2 Silver, 3 Gold, 4 Platinum, 5 Diamond, 6 Crystal, 7 Omega, 8 Ultima; names and order confirmed from the game's ColosseumMatchRank sheet). Only open question: what number, if any, the card gives for Crystal and up. HWM leaves the number out when it's 0. No need to go looking for one; check it if such a player ever shows up.
   - **Rival Wings:** Hidden Gorge results are read (ManeuversRecord: winner from the banner text, K/D/A, damage to PCs and to other, healing, ceruleum). Damage to PCs vs Other is assumed from the label order (offsets 17 and 18); confirm against an in-game results screen. A draw is saved as winner 0 (draws can't be set up on purpose, so this stays untested unless one happens).
3. **Grouping tab.**
4. **Overworld tracking (the sonar way).** Planned for before release if it stays on track: the zone visits are designed, and hunts and FATEs are roughly planned. Tracking everyone's position all the time would be ideal but far too much data, so each zone visit works like a sonar ping instead:
   - **A visit** starts when you enter a location. Every location counts as its own zone, except inns and housing interiors: they belong to the city or housing district they're in, so stepping inside doesn't start a new visit.
   - **Duties don't end it:** queuing out and coming back continues the same visit. Going to another location or logging off ends it.
   - **Everyone met once per visit:** whoever is there when you arrive, plus anyone who arrives later, but no one twice. Three days in Limsa next to the same friend is one meeting.
   - **Saved per person:** the time and the x/y where you first saw them in that visit, for map dots. Meeting someone indoors puts their dot where that building stands on the outdoor map (the inn in its city, the house or apartment building in its ward); a housing visit is labelled by its ward, such as "Mist Ward 5", with no plot or room detail.
   - **Shown as** a map of each zone with where and when you met people.
   - **Times Seen:** undecided whether plain zone visit run-ins count towards it at all (leaning no); hunt trains, FATEs and fishing would.
   - **Housing wards only:** an Overworld setting that tracks housing wards and nothing else, for people who mainly want RP events.
   - **Hunts and FATEs:** overworld events of their own, so a hunt train or a FATE you joined together is remembered, not just the zone visit.
   - **Hunt trains:**
     - **Start:** engaging an A or S rank in the open world (with coordinates being shouted) starts watching for a train: from then on HWM collects everything a hunt train needs (who is at each mark, the route, the coordinate shouts). S ranks count the same as A ranks, which is why the end timer is 8 minutes.
     - **Each mark:** record who is there. The train keeps a running list of the people at each hunt, and a route of where each mark was fought, in order.
     - **Hunters:** anyone present at 4 or more marks counts as part of the train. People at fewer are left alone: they keep their normal zone meetings and aren't added to the train.
     - **Conductors:** the coordinates are tracked from shout. Only shouts with a map link count. Anyone who shouts them 6 or more times is a conductor; whoever shouts them most is the main one.
     - **End:** 8 minutes without a mark, changing worlds, entering a duty, more than 3 minutes in a city, 5 "tyft" messages in shout, or the party disbanding.
     - **After it ends:** HWM checks whether a train actually happened. If no marks were fought, nothing changes. If one did, it creates the hunt train encounter from the people at the marks, then deletes those hunters' zone visit meetings in the train's zones between its start and end, so they become one hunt train meeting instead of many overworld ones (Times Seen updated to match). This keeps the data lean, since trains can have hundreds of people.
     - **Shown:** the conductor or conductors at the top, then the route you followed on the map, then the attendance list with each rider's class. No per-mark counts and no left-early marking, since a crowd too big to load can't be told apart from someone leaving.
     - **Saved:** one hunt train encounter, one row per rider (with class, and a conductor marker), a party flag like field ops so riders you partied with get the party symbol, and one row per mark on the route (where and when).
     - **Flavour:** show each mark's hunt image (the game has art for hunt marks, likely in the mob hunt sheets) along the route.
   - **S rank hunts:** during a train, an S rank is a special mark on the train's route. On its own it's simply an overworld event, handled like a Bozja CE: the people who fought it are recorded as joining that event within the zone visit. SS ranks get a hook for their minion spawn window, so the minions and the SS count as one event.
   - **Fishing:** a third overworld event, for fishing together at the same spot (such as camping a big fish window). Ocean fishing is already its own duty category. How to detect it is still open: probably you and nearby players fishing at the same fishing hole. Other gathering (mining, botany) isn't a social event and won't be tracked as one.
   - **What counts as overworld:** Cosmic Exploration and the Firmament are overworld zones, and so is the Gold Saucer itself. The Diadem is a duty but plays like a field op, so when it's logged it should behave like a field op on Instance tracking (today it has its own Diadem duty category). Treasure map rooms are item 1.
5. **Player list management.** Overworld tracking will add hundreds of players an evening, so the list needs a way to stay findable. Ideas: split Known players (shared a duty, event or PvP match, or have a tag or note) from passersby (only shared a zone) and show Known by default; sort by how well you know someone (times met, last met, tags and notes); find people through places, so an overworld visit lists who was there; search by world, tag, group or where you met; an optional auto-forget for passersby met once (off by default). Leaning towards Known vs passersby plus finding people through places.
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

## Before Release

- **Strip nameplates and alerts.** HWM is lazy player memory: nothing pushed at you in the moment. Drop their columns in a migration.
- **Remove the probes** (PvP and raid status) and the dead "Entering X()" log lines.
- **Work on non-English clients.** Duty types are recognized by English words in duty names ("(Extreme)", "(Savage)", "Delubrum Reginae"), so 97 or 98 duties get the wrong type in Japanese, French and German. Deep dungeon floor sets are read from names like "(Floors 1-10)", which fails for all 50 in Japanese, 30 in French and 15 in German. Not being worked on now, since other languages can't be tested here. Plain game IDs cover only part of it: Delubrum Reginae (territory use 52 and 53) and deep dungeon floor sets (place name plus content ID order) work, Savage raids need a list of `ContentUICategory` IDs that grows every expansion, and nothing marks older Extreme trials. Handle with care.
- **Translations.** On hold for the same reason. `TRANSLATION.md` lists all player-facing text with its meaning and official FF14 match. Once the wording settles: move the hardcoded text into `Language.resx`, fix the glued-together sentences, then translate Japanese, French and German first and have a native player check each.
- **Remove unused strings** and PlayerTrack's leftover XML docs.
- **Leave PlayerTrack behind:** drop `LegacyDataImporter` and the other PlayerTrack items; HWM won't import PlayerTrack data.
- **Squash every migration into one,** as the last step after all other schema changes. Mark it as applied in your own data.db first.
- **Version number** (still 3.6.1.1 from PlayerTrack), **README finishing touches** (screenshots with names hidden, install steps, anything tracked since the rewrite), and the **AI disclosure** block (your own words).

## Stretch Goals

- **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Completion Tags already hands out tags on a completion; what's left is threshold tags and ones that work without any setup.

## Needs Testing

- **NM and CE rejoin:** stepping out of an NM or CE circle and back in within 15 minutes, in the same instance, should keep one event instead of two. Leaving the instance, merging the visit or killing the NM should still start a new event. NMs should be saved as cleared once their monster dies.

- **Party Finder message on encounters:** join a PF for a specific duty and enter it; the encounter page should show its objective and message, also after re-entering with the same party. A different duty with that party should show nothing, and after it the listing is forgotten until you open it again. The same goes for the party disbanding or you leaving it (10 seconds alone, loading screens don't count). On PvP matches, where the standings take the top right, the listing moves to its own Party Finder tab with a bigger version (languages and condition icons included). Condition icons are confirmed against the game (fixed slots: 60641 Unrestricted Party, 60642 Minimum IL, 60647 Silence Echo, then the loot rule: 60645 Greed Only, 60646 Lootmaster). The Have we met? button should sit in the same place on alliance listings as on normal ones (the log says how far it moved it). Still unknown: whether your own listing clears after it fills or is cancelled (`OwnListingId`), and which duty IDs listings use for deep dungeons and field ops. The log has a `[PartyFinder]` line for each listing joined and saved. The listing's leader should get the PF icon after their name on that run, and its tags (duty completion, loot rule, Beginners Welcome and the rest) should show in the Party Finder box in the top right.
- **Merging field op visits:** merging a finished visit worked live. Still to check: "Merge with Previous Visit" on the visit you're still inside, which should keep recording into the older visit, keep every event and player, add up deaths, and count each player once in Times Seen.
- **Player list job icon in field ops:** with the list icon on Most Seen Job or Last Seen Job, a player who joins a CE, FATE or NM with you should get their field op job counted straight away (once per job per visit) and the icon should update without a reload.
- **Field op raid clears:** the Forked Tower (final boss death, or a tomestone or obol reward) should mark the raid cleared on its own. Castrum Lacus Litore and the Baldesion Arsenal already did live; the Dalriada uses the same mettle and boss signals.
- **Soup marker:** marking support worked live both ways (support joining your run, and joining as support yourself). Still to check: right-clicking a player on the raid page should let you add or remove it.
- **PvP:** a Rival Wings match saved live (only match 1685 so far, backfilled from the probe log). Then remove the probe.
- **Forked Tower: Blood and Magic (Extreme):** read the Resurrection Restricted ID from the temporary Raid Probe log, then remove `RaidStatusProbe.cs`.
- **Deep dungeon completions:** only the final floor set (such as 191-200) counts as a completion. Earlier sets should show in the encounter list without the completed color and stay out of the Completed filter, and the run should only show as completed after the final set.
- **Field op raids in the encounter list:** confirmed for the Bozja raids, the Baldesion Arsenal and the Forked Tower: Magic; check the Forked Tower: Blood opens straight to its raid too.
