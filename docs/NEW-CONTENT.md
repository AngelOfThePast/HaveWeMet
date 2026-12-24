# Adding new game content

What to do in HWM when the game gets something new. It is written so you can do every step by yourself.

All paths start in `HaveWeMet.Plugin/` unless they start with `tools/` or `docs/`. A name in brackets after a path is the list or method to change inside that file. Checked against the game's files on 2026-12-24 (patch 7.5x).

- [After a patch](#after-a-patch)
- [Finding a number](#finding-a-number)
- [Everything HWM tracks](#everything-hwm-tracks)
- [Duties](#duties): dungeons, guildhests, trials, raids, ultimates, deep dungeons, variants, treasure dungeons, Gold Saucer, ocean fishing, solo
- [PvP](#pvp): maps and modes
- [Field operations](#field-operations): zones, critical engagements, raids, FATEs, jobs
- [Overworld](#overworld): zones and maps, hunts, FATEs, interactions, passersby
- [Players](#players): jobs, Evolved jobs, races, clans, genders, worlds, social lists
- [Roulettes and Party Finder](#roulettes-and-party-finder)
- [Recipes](#recipes): a new duty type, a new kind of meeting, new text, a database change
- [What the tests can't see](#what-the-tests-cant-see)
- [Weak spots today](#weak-spots-today)

## After a patch

1. **Wait for Dalamud.** After a big patch no plugin loads until Dalamud and FFXIVClientStructs are updated. For a new API level, change the number after `Dalamud.NET.Sdk/` at the top of `HaveWeMet.Plugin.csproj`. If the build then has errors, each one names the file, line and what was renamed.
2. **Run the new content tests** from the repo folder, with the game updated:

   ```powershell
   dotnet run --project tools/ProcessingTests -- NewContent
   ```

   `ok` means nothing to do. A `FAIL` names what is new and the file to add it to:

   ```
   FAIL  Every region you can teleport to has its own emblem and color
         add to Processing/Activities/ZoneVisits/RegionEmblems.cs (ByRegion): 5100 Meracydia
   ```

3. **Add what it names.** The sections below say how. Copy the line above the spot and change the name and number. HWM keeps recording in the meantime, just with a plainer name or icon.
4. **Run every test**, the same command without `-- NewContent`.
5. **Build**, when you aren't in a duty or a queue, since it reloads the plugin:

   ```powershell
   dotnet build HaveWeMet.Plugin/HaveWeMet.Plugin.csproj -p:Platform=x64
   ```

6. **Play the new thing once**, then check it with the "Check" line of its section.

**Trying something new before it exists:** the tests can also install a made-up expansion and play through it, in memory only. It has a new town, field and region, two jobs, a race, every kind of duty, a deep dungeon, PvP maps and a mode, a field op, hunts and FATEs:

```powershell
dotnet run --project tools/ProcessingTests -- patch
```

The made-up content is in `tools/ProcessingTests/PretendPatch.cs`. Each line copies a real row of the game's files and changes its name and numbers, so to try another idea, add a line there and a test in `tools/ProcessingTests/Tests/PretendPatchTests.cs`. Add a test's name to run the ordinary ones with the made-up expansion in, such as `-- patch DutyTests`.

If a test says a list doesn't exist anymore, someone renamed it in the code: change the name in `tools/ProcessingTests/Tests/NewContentTests.cs`.

## Finding a number

Nearly every list wants a number from the game. This finds them by any part of the English name:

```powershell
dotnet run --project tools/ProcessingTests -- find "Worqor"
```

It searches duties, zones, duty types, monsters, FATEs, critical engagements, deep dungeons, classes, phantom jobs, statuses, items, chat messages and window texts. For a duty it gives the territory number, which is the one HWM uses, and which duty type HWM files it under.

Two monsters can share a name. The right one is usually the highest number, since new ones go at the end.

HWM's own log also has numbers. Open it in game with `/xllog` and search for `[Deep Dungeon]`, `[PvP]`, `[Fate]`, `[HuntTrain]`, `[PartyFinder]` or `[Clears]`.

## Everything HWM tracks

"By itself" means a new one is recorded, named and shown without any change.

| What | A new one works by itself? | What you may have to add |
|---|---|---|
| Dungeon, guildhest, trial, Extreme, Unreal | Yes | Nothing |
| Raid, Savage, alliance raid, Chaotic, Ultimate | Yes | Nothing |
| Deep dungeon | Mostly | The zone of its entrance |
| Variant and Criterion | Yes | Nothing |
| Treasure dungeon | Mostly | Tile art, rare guests, new messages |
| Gold Saucer duty (GATE, race, mahjong) | Yes | A results screen, if it has scores worth keeping |
| Ocean fishing route | Yes | Nothing |
| Solo duty | Yes | Nothing, or a duty type |
| Frontline map | Mostly | The name of its objective |
| Crystalline Conflict or Rival Wings map | Yes | Nothing |
| PvP mode | Only that you were in it | Everything about its results |
| Field operation, same series | Mostly | Its raid's last boss, new jobs |
| Field operation, new series | Mostly: it follows your field op settings | Its duty type, statuses and jobs |
| Critical engagement | Yes | Nothing |
| Field op raid | Mostly | Its last boss |
| Overworld zone and its map | Mostly | The region's emblem and color |
| Hunt marks | Yes | Portraits; short names for a new expansion |
| FATE | Yes | Nothing |
| Emote | Yes | Nothing |
| Passersby | Yes | A new kind of area may need an icon |
| Job | Yes | Nothing, unless it is a new kind of role |
| Evolved and Reborn modes | The job yes, the mode no | Everything about the mode, once it can be read |
| Race | Yes | Nothing |
| Clan | Saved, but never shown | Everything about showing it |
| Gender | Saved, but shown as N/A | Its name and symbol |
| Phantom job | Yes | A short name |
| World, data center | Yes | Nothing |
| Roulette | Yes | Nothing |
| A whole new duty type | Saved as Other, clears included | [The recipe](#a-new-duty-type) |
| A whole new kind of meeting | No | [The recipe](#a-new-kind-of-meeting) |

## Duties

Anything with a Duty Finder entry is a duty, and everyone in it is saved. The type comes from the game's own duty type number, in `Processing/Activities/Duties/DutyCategories.cs` (KnownCategory). Clears, wipes, deaths, first clears, rewards, settings, tags, mark rules and list filters all follow from the type.

**Check for any duty:** clear it once. It should be in the Encounters list with the right pill, duty type and clear. The log has a `[Clears]` line saying what was saved.

### Dungeon or guildhest

Nothing to add.

### Trial, Extreme and Unreal

Nothing to add. High End duties under Trials count as Extreme. For older ones, and for Unreal, HWM reads "(Extreme)" and "(Unreal)" in the name. Each new Unreal is a duty of its own, so its clears stay apart from the last one's, and Tell/Retell works on it right away.

### Raid, Savage, alliance raid, Chaotic and Ultimate

Nothing to add.

- **Savage:** High End raids, or "(Savage)" in the name.
- **Alliance raid:** a raid with 3 or more parties.
- **Chaotic:** the game has its own duty type for it. A High End alliance raid also counts as Chaotic. If the game ever adds alliance raids in Savage that aren't Chaotic, change `RaidCategory` in `DutyCategories.cs`.
- **Ultimate:** the game's own duty type.

### Deep dungeon

Its floor sets come from the duty names, such as "Pilgrim's Traverse (Stones 1-10)". Any word works in place of Stones, and any number of sets.

Add:

1. **The entrance.** `Processing/Activities/DeepDungeons/DeepDungeonSaveSlots.cs` (DeepDungeonByEntrance): the zone where you enter, and the deep dungeon's number. HWM needs it to know which saves you deleted. Use `find` for both, or open the save menu there once and the log says `Save menu opened in territory X`.
2. **How far a failed run can continue.** `Processing/Activities/DeepDungeons/DeepDungeonSets.cs` (IsRecoverable) says floor 100 for the Palace of the Dead and 30 for the rest. If the new one is different, add it there.
3. **Only if the test says a floor set can't be read:** the names changed shape. Fix `FloorPattern` in the same file. Sets that aren't 10 floors also need `FloorsPerSet` changed, here and in `DeepDungeonSaveSlots.cs`.

A harder version of the last boss, like the Final Verse, is a separate duty type (39) without floors. It counts as a Trial and keeps the deep dungeon icon and color. Another one with the same duty type gets the same by itself.

**Check:** clear one set, leave, and go back in. It should stay one run with two floor sets.

### Variant and Criterion

Nothing to add. Every version is a duty of its own: the variant, Criterion, Criterion (Savage), and The Merchant's Tale's (Advanced). Only the game's High End flag gives a High End look, and Criterion (Savage) doesn't have it.

The route you took in a variant isn't tracked.

### Treasure dungeon

It is recorded and grouped with other maps by itself. What happens inside comes from chat messages, in `Game/Activities/TreasureDungeons/TreasureDungeonTracker.cs`:

- **Dungeons with doors** reuse the same gate messages, so the chamber reached works by itself.
- **Dungeons with a roulette** reuse the same summon messages. The Excitatron has its own pair, so a new dungeon could too. If a run shows no tiles, open `treasure-probe.log` in HWM's config folder (`%AppData%\XIVLauncher\pluginConfigs\HaveWeMet`), find the message for a summon, and add its number as a constant and a `case` in `FollowRun`.
- **Tiles** use the dungeon's own floor art when it sits where the others keep it, and borrow the Gymnasion Agonon's when it doesn't. Its own art goes in `Frontend/Windows/SharedComponents/Activities/TreasureTiles.cs` (the Vault Oneiron is the example).
- **Rare guests** (the Keeper of the Keys, Fuath tricksters) are in `RareGuestNameIds`. The test finds new numbers for those two. A guest with a new name has to be added by hand.

**Check:** run it once. The run's page shows tiles or the chamber you reached.

### Gold Saucer and GATEs

- **GATEs in their own instance** (Leap of Faith, Air Force One, Blunderville, Keybound Brawler) are duties, so a new one is saved under Gold Saucer by itself.
- **GATEs out on the Gold Saucer floor** aren't tracked as anything. The people there are only passersby. Tracking them would be [a new kind of meeting](#a-new-kind-of-meeting).
- **Clears** aren't counted for the Gold Saucer, except in Keybound Brawler. Another one like it goes in `DutyCategories.cs` (IsKeyboundBrawler, HasClears).
- **Scores** need the results screen read. `Game/Activities/Pvp/BrawlerScores.cs` and `BrawlerResultsWatcher.cs` are the example to copy.
- **A new lobby** with its own zone, like Keybound Square, gets the Gold Saucer icon in `Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs` (AreaIcon).

### Ocean fishing

A new route works by itself, since routes share the boat's duty. HWM saves who was on the boat and calls every trip Ocean Fishing; it doesn't save which route. A new kind of boat also works, as long as the game gives it the same area use (46).

If you want routes told apart, the game lists them in the `IKDRoute` sheet, and something in `Game/Activities` would have to read the current one.

### Solo duties

Nothing to add. It is saved as a duty with nobody in it. If the game gives it a new duty type, either give it one ([recipe](#a-new-duty-type)) like Crucible of the Unbroken, or leave it under Other by adding its number to `DutyCategories.cs` (TypesLeftAsOther). Remember the rule: HWM remembers players, so solo content gets a duty type and nothing more.

## PvP

### A new Frontline map

The match, teams, scores, kills, deaths, damage, healing, medals and averages all work, as long as the results window keeps its layout.

Add the name of the objective score in `Processing/Activities/Pvp/PvpStats.cs`:

1. Add a constant with the map's territory number, next to `WorqorChirteh`.
2. Add it to `FrontlineObjectiveName`. Use one of the names there, or add a new text ([recipe](#new-text)).
3. If the score is a time instead of a number, add it to `IsTimedObjective`.
4. If the map has no personal objective score, add it to `FrontlinesWithoutObjectives` in `NewContentTests.cs` instead.

Until then the score is saved and only its column is hidden, so nothing is lost.

If the map splits damage between players and something else, like the Fields of Glory do with ice, its numbers sit elsewhere in the window: copy `ReadShatterPlayers` in `Game/Activities/Pvp/PvpResultsParser.cs`.

**Check:** finish one match, stay for the results, and compare a few rows with the game's window. The log says `[PvP] Saved Frontline results`.

### A new Crystalline Conflict or Rival Wings map

Nothing to add.

### A new mode

Until it is added, matches are saved under PvP with everyone in them, but without results, teams or medals. Results can't be filled in later, so do this one early. In order:

1. **The mode:** add it at the end of `DataModels/Activities/PvpMode.cs`.
2. **How to recognize it:** `Processing/Activities/Pvp/PvpModes.cs`: its area use number (the test prints it) in `Of`, its name in `Name`, and the mode in `All`.
3. **Its results window:** `Game/Activities/Pvp/PvpResultsParser.cs`. Find the window's name with `/xldata` (Addon Inspector) while the results are open, add it to `AddonNames` and `Parse`, and write a `Parse...` method like `ParseRivalWings`. The same inspector lists the window's values in order; those positions are the offsets at the top of the file.
4. **Teams and score:** `Processing/Activities/Pvp/PvpTeams.cs` (Name, Icon, ScoreText) and `Processing/Activities/Pvp/PvpStats.cs` (ObjectiveName, and Placing if it has more than 2 teams or draws work differently). Three team scores fit in the database; a mode with more teams needs a [database change](#a-database-change).
5. **Banners:** `Frontend/Windows/Pages/Encounters/EncounterPage/Pvp/PvpTeamStyle.cs` (Arts) and `PvpMatchResult.cs`, which decides how a win and a draw look.
6. **Text** for the mode, its teams and its objective ([recipe](#new-text)).

Settings, medals, averages and the player page follow by themselves.

**Check:** the same as a Frontline map, for a win, a loss and a draw.

### New ranks

A tier above Ultima shows as "Tier 9" until you name it in `Processing/Activities/Pvp/PvpTiers.cs` (ToString).

## Field operations

### A new zone in a series HWM knows

Eureka, Bozja and the Occult Crescent each have a duty type, so a new zone with the same one works by itself: the visit, merging, critical engagements and jobs.

### A new critical engagement

Nothing to add. Its name and icon come from the game.

### A new raid

Any engagement the game marks as a raid (type 4) gets its own page and duty row by itself. Add in `Processing/Activities/FieldOps/FieldOpRaids.cs`:

1. **The last boss** in `FinalBossNameId`, so HWM knows the raid was cleared. `find` the raid and the boss for both numbers.
2. **A Forked Tower:** its number in `ForkedTowerIds`, for the icon.
3. **A Bozja raid:** its number in `IsBozjaRaid`.

HWM tells who is inside by a status everyone in the raid has (Hoofing It, or Duties as Assigned in Bozja). If the raid list stays empty, the new raid uses another status: look at your own while inside, `find` its number, and add it to `Game/Activities/FieldOps/FieldOpReader.cs` (InsideRaidStatusIds).

Clears are also read from rewards, in `Game/Activities/FieldOps/FieldOpRaidClearWatcher.cs`. New coins can be added there, but the boss is enough.

**Check:** the raid is an event of the visit, with its players, and is marked cleared after the boss dies.

### New FATEs and notorious monsters

- **Notorious monsters like Eureka's** are recorded by themselves, named after their FATE. To show the monster's name instead, add the FATE and the monster to `Processing/Activities/FieldOps/NotoriousMonsters.cs` (NameIdsByFate).
- **Ordinary FATEs inside field operations** (Bozja's skirmishes, the Occult Crescent's FATEs) aren't events, today's included. The people there are saved with the visit.

### New phantom jobs

Recorded by themselves, with a short name made from the last word, such as pNEC. A nicer one goes at the end of `Processing/Activities/FieldOps/PhantomJobs.cs` (Codes).

### A new series

1. Its duty type number in `DutyCategories.cs`: a constant, and add it to the `FieldOperation` line in `KnownCategory`. Until then HWM knows it is a field op because 72 or more parties fit in it (FieldOpPartyCount), and your field op settings apply. A smaller one would be saved as an Other duty, with everyone in it.
2. If its engagements aren't the game's usual critical engagements, a new reader in `Game/Activities/FieldOps/FieldOpReader.cs`.
3. If you join its fights by a status, like in Bozja, that status in the same file.
4. If it has jobs of its own, something like `PhantomJobs.cs` for them, and a new tag type.
5. Its lobby's icon in `DefaultTagCatalog.cs` (AreaIcon), like Gangos and the Phantom Village.

**Check:** one visit with an engagement, a raid and a job change.

## Overworld

### A new zone and its map

Recorded by itself. The map is the game's own, with aetherytes, zone exits and the map picker for zones with several maps. Every town and field zone in the game had its picture on 2026-12-24.

Add when the zone is in a new region:

1. **Emblem and color:** `Processing/Activities/ZoneVisits/RegionEmblems.cs`. Make an emblem from its place in the game's Teleport window picture (`ui/uld/Teleport_hr1.tex`, positions at half its size) and a color, then add the region to `ByRegion`. It has an aetheryte until then.
2. **A zone that looks different from its region**, like Solution Nine: `ByArea` in the same file.

A gate that isn't on the map as a normal exit (Tertium is one) goes in `Processing/Activities/HuntTrains/Aetherytes.cs` (WaysOut). It only matters for the path on hunt train maps.

**Check:** walk through it with people around, then open the visit. Dots should sit where people stood.

### Hunts

A, S and SS ranks and their minions come from the game, so new marks work by themselves: names, ranks, trains, bills and maps.

Add for a new expansion:

1. **The short name** for its trains: `Processing/Activities/HuntTrains/HuntNames.cs` (Expansions). Trains use its full name until then.
2. **Who posts the marks:** `Processing/Activities/HuntTrains/HuntDescriptions.cs` (Associations), as a [text](#new-text). It says "local hunt" until then.
3. **The bill:** `Frontend/Windows/Pages/Encounters/EncounterPage/HuntTrains/HuntBills.cs` (Posters). The picture is most likely `ui/uld/MobHunt7_hr1.tex`. Copy the last line and change its numbers until the bill, seal, rank and name sit right. It uses the last expansion's bill until then.
4. **Portraits**, whenever you like: `tools/HuntPortraits/HUNT_PORTRAITS.md`. Without one, the bill shows the name.

These three lists are in expansion order, so only add at the end.

If a new expansion has something above SS, or another message when SS minions appear, that is `Processing/Activities/HuntTrains/HuntMarks.cs` and `Game/Activities/HuntTrains/HuntShoutWatcher.cs`.

**Check:** one S rank and one train.

### FATEs

Nothing to add, in new zones too. HWM reads the FATE's name, circle and result from the game. Special FATEs with their own rules still count, as long as you fight or interact.

### Interactions

A new emote works by itself. Another kind of interaction, such as a new way to trade or play together:

1. Add it at the end of `DataModels/Activities/Interactions/InteractionKind.cs`.
2. Something in `Game/Activities/Interactions` that notices it, like `EmoteWatcher.cs`.
3. `Processing/Activities/Interactions.cs` and `Database/Repositories/Activities/InteractionRepository.cs`, which only save emotes today.
4. `Frontend/Windows/SharedComponents/Activities/Interactions`, so it has a name and icon.

### Passersby

New zones, towns and housing wards work by themselves. The test tells you about a new kind of area (Cosmic Exploration was one). Then:

1. Its icon and color in `DefaultTagCatalog.cs` (AreaIcon), and its number in `AreaUses` there.
2. If it is an indoor place that belongs to an outdoor one, like an inn or a house: `Game/Activities/ZoneVisitPlaces.cs` (OutdoorTerritory).
3. Its number in `CheckedAreaUses` in `NewContentTests.cs`, once it looks right.

New housing works by itself if it uses the same kind of ward.

## Players

### A new job

Nothing to add. Its name, short name, role, base class, icon and color come from the game, limited jobs included. The test checks each one.

- **An icon outside the usual row** (62100 plus the job's number): `DefaultTagCatalog.cs` (JobIconBase).
- **A new kind of role**, next to tank, healer, melee, caster and physical ranged: `Game/Sheets/JobRoleLookup.cs` (the `JobRole` list at the bottom, `RoleIn`, `NameOf` and `DisplayOrder`), its color in `DefaultTagCatalog.cs` (RoleUiColor), and a [text](#new-text).

**Check:** meet someone on it. Their class pill and Most Seen Class should show it.

### Evolved and Reborn jobs (8.0)

What Square Enix has announced: each of today's jobs gets two modes, Reborn (how it plays now) and Evolved. You can switch any time outside of battle, and level and gear are shared. The jobs added in Evercold are Evolved only, and limited jobs have no modes.

So a mode looks like something on top of a job, not a job of its own, and HWM should keep counting the job by itself. It won't know which mode someone is in.

On patch day, find out which of these it is. `find` the job's name and look under Classes:

1. **Each job is listed once.** It is a mode, as announced. Nothing breaks. Whether HWM can show it depends on the game telling you other players' modes, most likely by a status or a new value on the character. If it does, copy how phantom jobs work: they are also a second thing on top of a job. See `Processing/Activities/FieldOps/PhantomJobs.cs` and `DataModels/Encounters/JobPair.cs`, which keep a job and a phantom job together.
2. **Each job is listed twice.** The game made them separate jobs. HWM then counts them as two classes. If they should count as one, make the new number lead to the old one in `Game/Sheets/JobRoleLookup.cs` (ResolveJob), the way gladiator leads to paladin.

Decide before building it: is seeing someone on Evolved Paladin and Reborn Paladin one class or two? Since they can switch between pulls, one class fits HWM's rules best.

### A new race

Nothing to add. Its name comes from the game, on the player page and in the `race:` search.

### A new clan

It is saved, along with the rest of the character's look, but HWM never shows clans or lets you search them, today's included. To add that, copy how races do it: `LoadRaces` in `Game/Sheets/Sheets.cs` with the game's `Tribe` sheet, `RaceName` in `DataModels/Players/Player.cs`, and the `race` line in `Processing/Players/PlayerList/PlayerSearchService.cs`. Everyone you already met gets theirs too.

### A new gender option

An old race getting its missing gender works by itself; that was the case for Viera and Hrothgar. A third option in the game's data would be saved, but the player page would say N/A and the search would call it male. Add it in:

1. `DataModels/Players/Player.cs` (IsFemale, RaceName, GenderName).
2. `Frontend/Windows/Pages/Players/PlayerPage/PlayerViewMapper.cs` (GetAppearance).
3. A [text](#new-text).

### A new part of a character's look

HWM saves the whole look as the game stores it, so nothing is lost. The parts are named in `DataModels/Players/History/CustomizeIndex.cs` and `CharacterAppearance.cs`.

### Worlds and data centers

From the game, so new worlds and moved ones work by themselves.

### Social lists

Friends, free company, linkshells and blacklist. A new kind is added at the end of `DataModels/SocialLists/SocialListType.cs` and named there (both methods, or HWM stops with an error). Then it needs reading in `Game/SocialLists/SocialListHandler.cs` and `Game/EventDispatcher.cs`, and showing in `Frontend/Windows/Pages/Settings/SocialListSettingsPage.cs`.

## Roulettes and Party Finder

- **Roulettes** come from the game.
- **Party Finder:** new duties work by themselves. A new category goes in `Game/Activities/Duties/PartyFinder/PartyFinderListing.cs` (SingleDutyCategories), if its listings are for one duty.

## Recipes

### A new duty type

For when the game adds a type and you want it to have its own name instead of Other. Its clears are saved from the first day. Crucible of the Unbroken is the example: search the code for `Crucible` to see every line.

1. `DataModels/Activities/Duties/DutyCategory.cs`: add it **at the end**. The numbers are saved in settings and mark rules, so putting it in the middle would mix up everyone's.
2. `Processing/Activities/Duties/DutyCategories.cs`:
   - a constant with the game's duty type number;
   - a line in `KnownCategory`, `Name` and `IconContentType`;
   - the lists at the top, if they fit: `TypesWithoutMarkers` (no left early or first to leave), `TypesWithoutClears` (it can't be cleared) and `TypesWithoutDuties` (no reason to pick a single duty). `HasDeaths` too, if nobody can die.
3. `Processing/Players/PlayerIdentifiers/NameplateMarks/MarkRuleDescription.cs` (AnyOf): the text for mark rules, such as "any Crucible board".
4. `Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs`: a color in `DutyTypeUiColors`. If the game left the type's name empty, also a line in `ContentTypeName`.
5. Two [texts](#new-text): the name and the "any" one.
6. Only if they fit: `Processing/Encounters/Medals/LeadMarkers.cs` (RaidTypes) if it has raid leads, and `Processing/Activities/Duties/RunGroups/RunGroups.cs` (IsNeverGrouped) if back to back runs shouldn't group.

Settings, list filters and mark rules pick it up by themselves. The tests check steps 2, 3 and 5. Old runs change to the new type too, since the type isn't saved with the run.

### A new kind of meeting

Something that isn't a duty and isn't one of today's kinds, like FATEs were. This is days of work, not a line in a list. FATEs are the cleanest example: search for `IsFateFarm`, and every place it appears needs an answer for the new kind.

1. **Decide the rules first:** when you count as there, who counts as there with you, when it starts and ends, and what makes two of them one meeting.
2. **Collect:** a reader in `Game/Activities/<Name>`, handed over with everything else in `Game/Players/TrackingFrame.cs` and `Game/Players/TrackingFrameWatcher.cs`.
3. **Work it out:** `Processing/Activities/<Name>`: one class that follows it and one that saves it, like `FateService.cs` and `FateSaver.cs`. `Processing/Activities/ZoneVisits/OverworldEventPlayers.cs` saves the people. It is called from `Processing/Players/PlayerTrackingService.cs`.
4. **Save it:** a [database change](#a-database-change) with a column on `encounters`, the same on `DataModels/Encounters/Encounter.cs`, the DTOs in `Database/DTOs/Encounters`, both directions in `Database/Mappings/Encounters/EncounterMappingProfile.cs`, and the queries that mention `fate_farm`.
5. **Count it:** a duty type (the recipe above, plus `OfEncounter` and `Icon`), `Processing/Encounters/EncounterTallyService.cs`, `Processing/Encounters/Medals/GoatMarks.cs`, `Processing/Players/PlayerCacheService.cs`, and `DutyCounts.cs` in `Processing/Players/PlayerIdentifiers/NameplateMarks`.
6. **Show it:** a page in `Frontend/Windows/Pages/Encounters/EncounterPage`, chosen in `EncounterPage.cs` (PageFor). Then `Processing/Encounters/Sessions/LoginSessions.cs`, `SessionEntryLabel.cs`, `SessionPage.cs` and `OverworldListPage.cs` in `Frontend/Windows/Pages/Overworld`, `EncounterListPage.cs`, `Frontend/Windows/MainWindow/MainPresenter.cs`, and `PlayerDutiesTab.cs` and `PlayerViewMapper.cs` in `Frontend/Windows/Pages/Players/PlayerPage`.
7. **Settings:** whether to record it, in `DataModels/Settings/WhatCountsAsMeeting` and its page in `Frontend/Windows/Pages/Settings/WhatCountsAsMeeting`.
8. **Test it:** copy a few from `tools/ProcessingTests/Tests/OverworldTests.cs`.

### New text

Everything a player reads is in `Frontend/Resources/Language/Language.resx`. Open it in Visual Studio, add a row with a name (no underscores), the text, and a comment saying what it means and where it shows. Visual Studio updates `Language.Designer.cs` by itself, and the code uses it as `Language.YourName`. Put `{0}` where a name or number goes.

### A database change

1. Back up `data.db` first.
2. Add a file to `Database/Migrations` with the next number, such as `M072_YourChange.cs`. Copy `M064_FateFarms.cs`: it adds a column and a table.
3. The long number in `[Migration(...)]` has to be higher than the last file's. HWM runs it once, the next time it loads.
4. Never edit a migration that has already run on someone's computer. Add another one.

## What the tests can't see

These only show up while playing. All of them fail quietly: the encounter is still saved, and part of it is missing.

- **Windows that changed layout:** PvP results, Crystalline Conflict ranks, Keybound Brawler scores, the deep dungeon save menu and Party Finder. HWM reads these by position. The log says "Couldn't read" for PvP and the save menu. The fix is the offsets at the top of the file that reads it.
- **A message with new numbers inside it.** The tests notice when a message's text changes, not what it carries.
- **Renamed or moved game memory.** That shows as a build error after Dalamud updates.
- **Whether you count as there** in something new.
- **How it looks on screen.** The tests check what is saved and which name, icon and color it gets, not the pages.

## Weak spots today

Found while writing this, 2026-12-24.

Fixed:

- Clears in a duty type HWM doesn't know weren't saved, so they would have been lost until an update. Now they are.
- Matches of a new PvP mode would have been joined into run groups.
- One empty or repeated phantom job name in a patch would have stopped jobs from being read.
- A zone without a name entry in the game's files would have stopped HWM from loading.
- The Final Verse was under Other and its clears weren't saved. It is a Trial now.
- A whole new field op series counted as an ordinary duty, so everyone near you there would have been added to your player list. The made-up expansion showed this. HWM now knows a field op by how many people fit in it.
- Treasure dungeons without tile art where HWM looks, such as the Excitatron 6000, drew empty tiles. They borrow another dungeon's now.

Still open:

- **Ordinary FATEs in field operations** aren't events.
- **GATEs on the Gold Saucer floor** aren't tracked.
- **Ocean fishing routes** and **variant routes** aren't told apart.
- **Clans** are saved but never shown.
- **A third gender option** would show as N/A and be searched as male.
- **Evolved and Reborn modes** can't be planned further until 8.0 is out and we see what the game shows about other players.
- **A results window that can't be read** only leaves a log line. Saving what the window held would make a new PvP mode much easier to add, and could save the match.
- **Duty types and floor sets are read from English names,** so other languages get some wrong (in the backlog).
