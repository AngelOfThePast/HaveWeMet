# How to add new game content

Find what's new in the table, click it, and do the steps in order. Every step says which file to open, which line to find, and what to put there.

- Paths start in `HaveWeMet.Plugin/`, unless they start with `tools/` or `docs/`.
- Names and numbers in the examples are made up. [Look up the real ones](#look-up-a-number).
- To jump to a line, press Ctrl+F in the file and paste the "Find" line.

## What's new?

| New in the game | Do I have to do something? |
|---|---|
| **A patch came out** | [Start here](#after-a-patch) |
| Dungeon, guildhest, trial, Extreme, Unreal | No |
| Raid, Fierce, Savage, alliance raid, Chaotic, Ultimate | No |
| A difficulty that never existed before, like Fierce once was | [5 steps](#new-difficulty) |
| Variant, Criterion | No |
| Solo duty, ocean fishing route | No |
| Deep dungeon | [2 steps](#new-deep-dungeon) |
| Treasure dungeon | [Only if something is missing](#new-treasure-dungeon) |
| GATE or other Gold Saucer duty | [Only if it can be cleared](#new-gold-saucer-duty) |
| A kind of duty that never existed before | [6 steps](#new-duty-type) |
| Hunts of a new expansion | [4 steps](#new-hunts) |
| Zone, town or map | No |
| Region | [2 steps](#new-region) |
| A kind of area that never existed before | [3 steps](#new-kind-of-area) |
| FATE, emote | No |
| Frontline map | [3 steps](#new-frontline-map) |
| Crystalline Conflict or Rival Wings map | No |
| PvP mode | [5 steps](#new-pvp-mode), and do it early |
| PvP rank | [2 steps](#new-pvp-rank) |
| Field op zone, critical engagement | No |
| Field op raid | [2 steps](#new-field-op-raid) |
| Notorious monster | [1 step](#new-notorious-monster) |
| Phantom job | [1 step](#new-phantom-job) |
| A whole new field op | [2 steps](#new-field-op) |
| Job | [Only for a new role](#new-role) |
| Evolved and Reborn jobs | [Check which way it went](#evolved-and-reborn-jobs) |
| Race, clan, world, data center | No |
| Third gender option | [3 steps](#new-gender-option) |
| Roulette | No |
| Party Finder category | [1 step](#new-party-finder-category) |
| A new way to meet people | [Big job](#new-way-to-meet-people) |

"No" means it is saved, named and shown by itself. Do one and look at it in the Encounters list to be sure.

## After a patch

**1. Wait for Dalamud.** No plugin loads after a big patch until Dalamud is updated. If its API level went up, then:

**Open** `HaveWeMet.Plugin.csproj`

Find:

```xml
<Project Sdk="Dalamud.NET.Sdk/15.0.0">
```

Change it to the new level:

```xml
<Project Sdk="Dalamud.NET.Sdk/16.0.0">
```

If the build has errors after that, each one names the file, the line and what was renamed.

**2. Update the game, then ask the tests what's new:**

```powershell
dotnet run --project tools/ProcessingTests -- NewContent
```

`ok` means there is nothing to do. A `FAIL` names the new thing:

```
FAIL  Every region you can teleport to has its own emblem and color
      add to Processing/Activities/ZoneVisits/RegionEmblems.cs (ByRegion): 5616 Pretend Region
```

**3. Do the steps** for each one it named, from the table above. Nothing is lost while you do. HWM keeps saving, with a plainer name or icon.

**4. Run every test:**

```powershell
dotnet run --project tools/ProcessingTests
```

**5. [Build](#build).**

## Build

Not while you are in a duty or a queue, since HWM reloads:

```powershell
dotnet build HaveWeMet.Plugin/HaveWeMet.Plugin.csproj -p:Platform=x64
```

## Look up a number

Type any part of its English name:

```powershell
dotnet run --project tools/ProcessingTests -- find "Worqor"
```

The number is in front of each name. It finds duties, zones, duty types, monsters, FATEs, critical engagements, field op raids, deep dungeons, classes, phantom jobs, statuses, items, chat messages and window texts.

If two monsters have the same name, the new one is the highest number.

**Icons and colors:** type `/xldata` in game and pick Icon Browser or UIColor.

## Add a text

Every word a player reads is in one file. A step that needs one gives you a table like this:

| Name | Value | Comment |
|---|---|---|
| Name in the code | What players read | What it means and where it shows |

1. Open `Frontend/Resources/Language/Language.resx` in Visual Studio.
2. In the last, empty row, type the name, value and comment.
3. Save. Visual Studio does the rest.

If the code says `Language` has no such name, the file wasn't saved, or the names don't match.

## New hunts

Trains, marks, ranks, names and maps work from the first day. The steps use a made-up Pretend Expansion, PX for short. Wherever you see Pretend or PX, put in the real one.

This is what looks unfinished in HWM until you do a step:

| What you see in HWM | Fixed by |
|---|---|
| The train is called "Pretend Expansion Train" instead of "PX Train" | Step 1 |
| Hovering a mark's bill says "the local hunt" | Step 2 |
| Bills have the Dawntrail paper and seal | Step 3 |
| Bills have the mark's name instead of its picture | Step 4 |

### Hunts step 1: the short name

**Open** `Processing/Activities/HuntTrains/HuntNames.cs`

Find:

```csharp
    private static string[] Expansions { get; } = ["ARR", "HW", "SB", "ShB", "EW", "DT"];
```

Change it to:

```csharp
    private static string[] Expansions { get; } = ["ARR", "HW", "SB", "ShB", "EW", "DT", "PX"];
```

### Hunts step 2: who posts the marks

When you hover a mark on a bill, HWM says who reported it, such as "A Dangerous Mark known by **the Dawn Hunt** to be located in Urqopacha." Each expansion has its own hunters. For a new one, HWM says "the local hunt" until you give it their name.

**1. Get the name from the game.** Read the new expansion's hunt board, or a bill you took from it. It says who is asking for the marks. This example calls them the Pretend Hunters.

**2. Write the name down for HWM.** Open `Frontend/Resources/Language/Language.resx` in Visual Studio. It opens as a table. Scroll to the empty row at the bottom, fill in its three boxes, and save:

| Name | Value | Comment |
|---|---|---|
| PretendHunters | the Pretend Hunters | Who posts the hunt bills of Pretend Expansion. Used inside a sentence about a mark. |

- **Name** is what the code calls it, without spaces. Use the same one in part 3.
- **Value** is what players see. Put the real name here. It goes in the middle of a sentence, so write "the" in small letters if the name needs it.
- **Comment** is a note for translators.

**3. Tell HWM to use it.**

**Open** `Processing/Activities/HuntTrains/HuntDescriptions.cs`

Find:

```csharp
Language.Guildship, Language.DawnHunt];
```

Change it to:

```csharp
Language.Guildship, Language.DawnHunt, Language.PretendHunters];
```

**You'll see,** after you [build](#build): hover a new mark on a bill, and it says "known by the Pretend Hunters".

If the build says `Language` has no `PretendHunters`, the table wasn't saved, or the name in it is spelled differently.

### Hunts step 3: the bill

Save the game's picture of the new bill. Its number goes up by one each expansion. Dawntrail is 6, so the one after it is most likely 7:

```powershell
dotnet run --project tools/ProcessingTests -- picture "ui/uld/MobHunt7_hr1.tex"
```

It prints where it saved the picture. Open it in Paint. Look for the paper you want and the round seal. The bottom left corner of Paint shows where your mouse is. For each of the two, write down:

- left: the first number, with your mouse on its left edge
- top: the second number, with your mouse on its top edge
- width and height: how big it is

**Halve all of them.** If the paper starts at 616, 0 and is 616 by 784, you write 308, 0, 308, 392.

**Open** `Frontend/Windows/Pages/Encounters/EncounterPage/HuntTrains/HuntBills.cs`

Find:

```csharp
        new("ui/uld/MobHunt6_hr1.tex", new Region(308, 0, 308, 392), new Region(616, 0, 72, 72), 0.2f, 0.4f, 0.42f),
```

Add under it:

```csharp
        new("ui/uld/MobHunt7_hr1.tex", new Region(308, 0, 308, 392), new Region(616, 0, 72, 72), 0.2f, 0.4f, 0.42f),
```

The numbers in order:

| Number | What it is |
|---|---|
| First `Region` | The paper: left, top, width, height, halved |
| Second `Region` | The seal, the same way |
| `0.2f` | How far down the rank is. 0 is the top of the bill, 1 the bottom |
| `0.4f` | How far down the name is |
| `0.42f` | How wide the rank is. 1 is as wide as the bill |

[Build](#build), open a hunt with one of the new marks, and look. Change the last three until the rank and name sit right, and build again.

### Hunts step 4: portraits

A portrait is the picture of the mark on its bill. The game has none that HWM can use, so you add your own, one for each mark. A bill without one shows the mark's name, so you can do these whenever you like.

**1. Get a picture of the mark.** Its background has to be see-through, or the bill gets a box around the mark. PNG is best. About 500 pixels wide is enough, and empty space around the mark is cut off for you.

**2. Look up the mark's number.** Type its name, as HWM shows it on the bill:

```powershell
dotnet run --project tools/ProcessingTests -- find "sally the sweeper"
```

It prints the number in front of the name:

```
Monsters
   13435  Sally the Sweeper
```

**3. Add the mark to the list.** The list tells the next command which folder and file name to use.

**Open** `tools/HuntPortraits/HUNT_PORTRAITS.md` and go to the very end. For the first mark of a new expansion, add all of this, with the mark's own name and number:

```
### Pretend Expansion

#### S Rank

#### A Rank

- Pretend sweeper 15003

#### SS Rank

#### SS Minion
```

For every mark after that, only add its line, under its rank:

```
- Pretend stalker 15004
```

The rank is on the bill in HWM. SS Minion is for the small ones that appear before an SS rank.

**4. Give HWM the picture.** Put in where your picture is, and the same number:

```powershell
powershell -File tools/HuntPortraits/add-hunt-portrait.ps1 -Source "C:\path\to\picture.png" -Number 15003
```

It answers `Saved Pretend Expansion\A Rank\Pretend sweeper 15003.png`. If it says the number is not a mark, its line in the list is missing or has another number.

**You'll see,** after you [build](#build): the mark's picture on its bill.

If the mark touches the edge of the frame, this makes it a bit smaller. Then build again:

```powershell
powershell -File tools/HuntPortraits/pad-hunt-portrait.ps1 -Number 15003
```

**Check hunts:** ride one train and fight one S rank. Look at the train's name, a bill, and what a bill says when you hover it.

## New region

Its zones are saved from the first day. Until you do this, they have an aetheryte as their emblem.

**1. Find the emblem.** Save the picture of the game's Teleport window and open it in Paint:

```powershell
dotnet run --project tools/ProcessingTests -- picture "ui/uld/Teleport_hr1.tex"
```

Find the new region's big square button. Put your mouse on its top left corner and write down both numbers from the bottom left of Paint. **Halve them.** For the color, use the color picker in Paint on the emblem, open Edit colors, and divide red, green and blue by 255.

**2. Add it.** The test named the region's number.

**Open** `Processing/Activities/ZoneVisits/RegionEmblems.cs`

Find:

```csharp
    private static RegionEmblem SolutionNine { get; } = new(239, 75, new Vector4(0.77f, 0.6f, 0.35f, 1f));
```

Add under it, with the left, the top, and red, green and blue:

```csharp
    private static RegionEmblem PretendRegion { get; } = new(205, 75, new Vector4(0.55f, 0.75f, 0.95f, 1f));
```

Find:

```csharp
        [4502] = Aetheryte,
```

Add under it:

```csharp
        [5616] = PretendRegion,
```

[Build](#build).

**Check:** walk through one of its zones, then open the visit. The place's pill has the emblem and color.

**A zone that looks different from its region,** like Solution Nine: do the same, but add its zone number to the `ByArea` list above.

## New kind of area

Only when the test says "area use". People there are saved already. It has its region's emblem until you do this.

**1. Pick an icon and a color** with `/xldata`.

**2. Add them.**

**Open** `Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs`

Find:

```csharp
    private const uint CosmicExplorationUiColor = 1;
```

Add under it. The first number is the area use from the test:

```csharp
    private const uint SettlementUse = 67;
    private const uint SettlementIcon = 61852;
    private const uint SettlementUiColor = 1;
```

Find:

```csharp
        if (use == CosmicExplorationUse)
```

Add above it:

```csharp
        if (use == SettlementUse)
        {
            return (TagIconType.Game, SettlementIcon, SettlementUiColor);
        }

```

**3. Tell the test you checked it.**

**Open** `tools/ProcessingTests/Tests/NewContentTests.cs`

Find:

```csharp
54, 56, 60, 63];
```

Change it to:

```csharp
54, 56, 60, 63, 67];
```

[Build](#build).

**Check:** walk around there with people nearby and open the visit. It has your icon, and the dots on the map are where people stood.

## New deep dungeon

Floors, runs and clears work from the first day. Without step 1, HWM can't tell when you delete a save there. The steps call the deep dungeon PretendDepths and the zone you enter it from PretendField. Put in the real names, without spaces.

**1. Its entrance.** HWM reads your saves when you open the save menu, at the NPC who lets you in. The menu doesn't say which deep dungeon it is for, so HWM goes by the zone you are standing in. It needs two numbers:

- **The deep dungeon's number.** The test says it, such as `5 the Pretend Depths`.
- **The zone's number.** In game, go to the NPC who lets you in and open the save menu. Then type `/xllog` and look for this line. The number in it is the one you need:

```
[Deep Dungeon] Save menu opened in territory 1391, which isn't a known deep dungeon entrance.
```

Now add both.

**Open** `Processing/Activities/DeepDungeons/DeepDungeonSaveSlots.cs`

Find:

```csharp
    private const uint PilgrimsTraverse = 4;
```

Add under it, with the deep dungeon's number:

```csharp
    private const uint PretendDepths = 5;
```

Find:

```csharp
    private const uint IlMheg = 816;
```

Add under it, with the zone's number:

```csharp
    private const uint PretendField = 1391;
```

This last one tells HWM that this zone's save menu belongs to this deep dungeon. Find:

```csharp
        [IlMheg] = PilgrimsTraverse,
```

Add under it, with the zone first:

```csharp
        [PretendField] = PretendDepths,
```

**2. Where a failed run ends for good.** In most deep dungeons, you can try again after a wipe up to floor 30. If the new one is the same, skip this step.

**Open** `Processing/Activities/DeepDungeons/DeepDungeonSets.cs`

Find:

```csharp
    private const int RecoverableFloors = 30;
```

Add under it, with its number and its last safe floor:

```csharp
    private const uint PretendDepths = 5;
    private const int PretendDepthsRecoverableFloors = 50;
```

Find:

```csharp
    public bool IsRecoverable => this.LastFloor <= (this.DeepDungeonId == PalaceOfTheDead ? PalaceOfTheDeadRecoverableFloors : RecoverableFloors);
```

Change it to:

```csharp
    public bool IsRecoverable => this.LastFloor <= this.DeepDungeonId switch
    {
        PalaceOfTheDead => PalaceOfTheDeadRecoverableFloors,
        PretendDepths => PretendDepthsRecoverableFloors,
        _ => RecoverableFloors,
    };
```

[Build](#build).

**Check:** clear one floor set, leave, and clear the next. It is one run with two floor sets. Open the save menu at the NPC again, and the line from step 1 no longer shows up in `/xllog`.

**If the test says a floor set can't be read,** its duty names look different from "Pilgrim's Traverse (Stones 1-10)". That is `FloorPattern` in the same file as step 2.

A boss duty like the Final Verse needs nothing. It counts as a Trial with the deep dungeon look.

## New difficulty

For a new word in brackets after a duty's name, the way Fierce came between Normal and Savage. The duty is saved from the first day, but under a difficulty it isn't: a new raid counts as Normal or Savage until you do this. After it, the runs you already have move to the new one too.

The steps are for a raid, and call the new difficulty Brutal. Put in the real name.

**1. [Add two texts](#add-a-text):**

| Name | Value | Comment |
|---|---|---|
| BrutalRaidDutyType | Brutal Raid | A duty type, shown on its own as a pill, a heading and a choice in lists. |
| AnyBrutalRaid | any Brutal raid | A condition of a mark rule, used inside a sentence. |

**2. Add the duty type.**

**Open** `DataModels/Activities/Duties/DutyCategory.cs`

Find:

```csharp
    FierceRaid,
```

Add under it. It has to be the last one, or everyone's settings get mixed up:

```csharp
    BrutalRaid,
```

**3. Recognize and name it.**

**Open** `Processing/Activities/Duties/DutyCategories.cs`

Find:

```csharp
    private const string FierceTag = "(Fierce)";
```

Add under it, exactly as it is in the duty's name:

```csharp
    private const string BrutalTag = "(Brutal)";
```

Find:

```csharp
            DutyCategory.FierceRaid => Language.FierceRaidDutyType,
```

Add under it:

```csharp
            DutyCategory.BrutalRaid => Language.BrutalRaidDutyType,
```

Find:

```csharp
            DutyCategory.NormalRaid or DutyCategory.FierceRaid or
```

Change it to:

```csharp
            DutyCategory.NormalRaid or DutyCategory.BrutalRaid or DutyCategory.FierceRaid or
```

Find:

```csharp
        if (HasTag(duty_name, FierceTag))
```

Add above it:

```csharp
        if (HasTag(duty_name, BrutalTag))
        {
            return DutyCategory.BrutalRaid;
        }

```

**4. Its text in nameplate marks.**

**Open** `Processing/Players/PlayerIdentifiers/NameplateMarks/MarkRuleDescription.cs`

Find:

```csharp
            DutyCategory.FierceRaid => Language.AnyFierceRaid,
```

Add under it:

```csharp
            DutyCategory.BrutalRaid => Language.AnyBrutalRaid,
```

**5. Its Raid Lead medal, and the test.** You can only mark someone as Raid Lead in the duty types on this list.

**Open** `Processing/Encounters/Medals/LeadMarkers.cs`

Find:

```csharp
DutyCategory.NormalRaid, DutyCategory.FierceRaid,
```

Change it to:

```csharp
DutyCategory.NormalRaid, DutyCategory.BrutalRaid, DutyCategory.FierceRaid,
```

**Open** `tools/ProcessingTests/Tests/NewContentTests.cs`

Find:

```csharp
"(Unreal)", "(Fierce)"];
```

Change it to:

```csharp
"(Unreal)", "(Fierce)", "(Brutal)"];
```

[Build](#build).

**Check:** do one. It says Brutal Raid in the Encounters list, and Brutal Raid is in the filter and in settings. It is at the end of those lists; `Processing/Activities/Duties/DutyCategories.cs` (ListOrder) is where Fierce got its place between Normal and Savage.

**If it is only a harder version of something HWM already has the right type for,** do nothing but the test in step 5.

## New treasure dungeon

It is saved and grouped with your other maps from the first day. Run it once, open the run, and look:

| What you see in HWM | Do |
|---|---|
| Tiles, or the chamber you reached | Nothing, you're done |
| No tiles and no chamber | [The messages](#treasure-messages) |
| A rare guest has no tile | [The guest](#rare-guests) |

Tiles look like the Gymnasion Agonon's when the new dungeon keeps its floor art somewhere else. That is fine to leave.

### Treasure messages

The dungeon announces its summons with chat messages HWM doesn't know yet.

**1. Find their numbers.** Open `treasure-probe.log` in `%AppData%\XIVLauncher\pluginConfigs\HaveWeMet`. It has every message of your run with its number. Find the one when monsters appear and the one when they are beaten. `find` with a few words of the message works too.

**2. Add them.**

**Open** `Game/Activities/TreasureDungeons/TreasureDungeonTracker.cs`

Find:

```csharp
    private const uint TrappedMessage = 6999;
```

Add under it:

```csharp
    private const uint PretendSummonAppearsMessage = 12001;
    private const uint PretendSummonBeatenMessage = 12002;
```

Find:

```csharp
            case SummonReplacedMessage:
```

Add under it:

```csharp
            case PretendSummonAppearsMessage:
```

Find:

```csharp
            case SlotSummonBeatenMessage:
```

Add under it:

```csharp
            case PretendSummonBeatenMessage:
```

[Build](#build) and run it again. If every tile is one kind too low (Lesser shows as nothing), move the `case PretendSummonAppearsMessage:` line down, so it is under `case SlotSummonAppearsMessage:`.

### Rare guests

**Open** `Game/Activities/TreasureDungeons/TreasureDungeonTracker.cs`

Find:

```csharp
    private static uint[] RareGuestNameIds { get; } = [8682, 8683, 9773, 9774];
```

Change it to have the guest's number under Monsters:

```csharp
    private static uint[] RareGuestNameIds { get; } = [8682, 8683, 9773, 9774, 15001];
```

[Build](#build).

## New Gold Saucer duty

A GATE or game that takes you to its own place is saved under Gold Saucer by itself. HWM doesn't count clears there. If the new one can be cleared, like Keybound Brawler:

**Open** `Processing/Activities/Duties/DutyCategories.cs`

Find:

```csharp
    private const uint KeyboundBrawlerId = 1359;
```

Add under it, with its number under Duties:

```csharp
    private const uint PretendervilleId = 1406;
```

Find:

```csharp
        return IsKeyboundBrawler(territory_id) || HasClears(category)
```

Change it to:

```csharp
        return territory_id == PretendervilleId || IsKeyboundBrawler(territory_id) || HasClears(category)
```

[Build](#build).

**Check:** clear it once. The encounter is marked cleared.

GATEs out on the Gold Saucer floor aren't saved at all. That would be [a new way to meet people](#new-way-to-meet-people).

## New Frontline map

Matches, teams, kills, medals and averages work from the first day. The column for the map's own score, like Occupations, stays hidden until you do this. The scores are saved, so old matches get it too.

If the map has no such score, do only step 3.

**1. What to call the score.** Use a text there already is, such as `Language.Occupations`, or [add a text](#add-a-text):

| Name | Value | Comment |
|---|---|---|
| IceBroken | Ice Broken | Heading of a result in Frontlines: how much ice someone broke. |

**2. Give the map its score.**

**Open** `Processing/Activities/Pvp/PvpStats.cs`

Find:

```csharp
    private const uint WorqorChirteh = 1313;
```

Add under it, with its number under Duties:

```csharp
    private const uint PretendGlacier = 1420;
```

Find:

```csharp
            WorqorChirteh => Language.ClaimTime,
```

Add under it:

```csharp
            PretendGlacier => Language.IceBroken,
```

Only if the game shows the score as a time, like 1:25, find:

```csharp
PvpMode.CrystallineConflict || territory_id == WorqorChirteh;
```

and change it to:

```csharp
PvpMode.CrystallineConflict || territory_id == WorqorChirteh || territory_id == PretendGlacier;
```

**3. Only if the map has no such score,** tell the test.

**Open** `tools/ProcessingTests/Tests/NewContentTests.cs`

Find:

```csharp
    private static uint[] FrontlinesWithoutObjectives { get; } = [FieldsOfGlory, OnsalHakair];
```

Change it to:

```csharp
    private static uint[] FrontlinesWithoutObjectives { get; } = [FieldsOfGlory, OnsalHakair, 1420];
```

[Build](#build).

**Check:** finish a match and stay for the results. Compare a few people in HWM with the game's window. If damage is wrong, the map has two kinds of damage like the Fields of Glory, and `Game/Activities/Pvp/PvpResultsParser.cs` (ReadShatterPlayers) shows how that map is read.

## New PvP mode

**Do this early.** Matches are saved with everyone in them, but their results can't be filled in later. Steps 1 to 3 give it a name, and 4 and 5 save the results.

**1. [Add a text](#add-a-text)** for its name:

| Name | Value | Comment |
|---|---|---|
| CaptureTheFlag | Capture the Flag | Name of the PvP mode. |

**2. Add the mode.**

**Open** `DataModels/Activities/PvpMode.cs`

Find:

```csharp
    RivalWings,
```

Add under it. It has to be the last one:

```csharp
    CaptureTheFlag,
```

**3. Tell HWM how to recognize it.** The test printed its area use.

**Open** `Processing/Activities/Pvp/PvpModes.cs`

Find:

```csharp
    private const uint RivalWingsUse = 39;
```

Add under it:

```csharp
    private const uint CaptureTheFlagUse = 68;
```

Find:

```csharp
[PvpMode.CrystallineConflict, PvpMode.Frontline, PvpMode.RivalWings];
```

Change it to:

```csharp
[PvpMode.CrystallineConflict, PvpMode.Frontline, PvpMode.RivalWings, PvpMode.CaptureTheFlag];
```

Find:

```csharp
            PvpMode.Frontline => Language.Frontlines,
```

Add under it:

```csharp
            PvpMode.CaptureTheFlag => Language.CaptureTheFlag,
```

Find:

```csharp
            RivalWingsUse => PvpMode.RivalWings,
```

Add under it:

```csharp
            CaptureTheFlagUse => PvpMode.CaptureTheFlag,
```

[Build](#build). Matches now have the mode's name and its own settings.

**4. Look at the results window.** Finish a match, and with the results open, type `/xldata` and pick Addon Inspector. Find the window in the list. Write down its name, which most likely ends in Record. Open its AtkValues, the numbered list of everything in it, and write down:

- the number of the line with how many players there were
- the number of the line with the first player's name
- the number of the line with the second player's name
- the number of the line with each team's score

**5. Read the window.**

**Open** `Game/Activities/Pvp/PvpResultsParser.cs`

At the top, compare your numbers with `PlayerCountIndex` (23), `FirstPlayerIndex` (24, and the name is the line after it) and `ValuesPerPlayer` (20, how far apart two players are). If yours match, these steps are enough. If they don't, the new window is laid out differently, and it needs its own version of `ReadPlayers` with your numbers.

Find:

```csharp
    public const string RivalWingsAddon = "ManeuversRecord";
```

Add under it:

```csharp
    public const string CaptureTheFlagAddon = "PretendRecord";
```

Find:

```csharp
[FrontlineAddon, CrystallineConflictAddon, RivalWingsAddon];
```

Change it to:

```csharp
[FrontlineAddon, CrystallineConflictAddon, RivalWingsAddon, CaptureTheFlagAddon];
```

Find:

```csharp
            RivalWingsAddon => ParseRivalWings(values),
```

Add under it:

```csharp
            CaptureTheFlagAddon => ParseCaptureTheFlag(values),
```

Find:

```csharp
    private static List<PvpPlayerResult> ReadShatterPlayers(IReadOnlyList<AddonValue> values)
```

Add above it, with the line of the first team's score in place of 1541:

```csharp
    private static PvpMatch ParseCaptureTheFlag(IReadOnlyList<AddonValue> values)
    {
        const int FirstTeamScoreIndex = 1541;
        var playerResults = ReadPlayers(values, _ => 0, splits_damage: false);
        var scores = Enumerable.Range(0, 2)
                               .ToDictionary(t => t + FirstTeam, t => Number(values, FirstTeamScoreIndex + t));
        var winner = scores.MaxBy(s => s.Value)
                           .Key;
        return new PvpMatch(PvpMode.CaptureTheFlag, winner, scores, playerResults);
    }

```

[Build](#build).

**Check:** play one, stay for the results, and compare a few people with the game's window. If a number is off, `/xllog` says "Couldn't read". Do it for a win, a loss and a draw.

Teams are called Team 1 and Team 2 until you name them in `Processing/Activities/Pvp/PvpTeams.cs` (Name), the way Rival Wings does. Banners are in `Frontend/Windows/Pages/Encounters/EncounterPage/Pvp/PvpTeamStyle.cs` (Arts). HWM can save up to 3 team scores.

## New PvP rank

It says "Tier 9" until you do this.

**1. [Add a text](#add-a-text):**

| Name | Value | Comment |
|---|---|---|
| PretendTier | Pretend | A Crystalline Conflict tier. |

**2. Open** `Processing/Activities/Pvp/PvpTiers.cs`

Find:

```csharp
            8 => Language.UltimaTier,
```

Add under it:

```csharp
            9 => Language.PretendTier,
```

[Build](#build).

## New field op raid

It has its own page and players from the first day. HWM doesn't know it was cleared until you do this. Look up the raid's number, and its last boss under Monsters.

**1. The last boss.**

**Open** `Processing/Activities/FieldOps/FieldOpRaids.cs`

Find:

```csharp
    private const uint ProtoOzmaNameId = 7981;
```

Add under it:

```csharp
    private const uint ForkedTowerPretendId = 67;
    private const uint PretendBossNameId = 15002;
```

Find:

```csharp
            BaldesionArsenalId => ProtoOzmaNameId,
```

Add under it:

```csharp
            ForkedTowerPretendId => PretendBossNameId,
```

**2. Only if it is another Forked Tower,** give it the Forked Tower's icon. In the same file, find:

```csharp
[ForkedTowerBloodId, ForkedTowerMagicId, ForkedTowerMagicExtremeId];
```

and change it to:

```csharp
[ForkedTowerBloodId, ForkedTowerMagicId, ForkedTowerMagicExtremeId, ForkedTowerPretendId];
```

[Build](#build).

**Check:** clear it once. The visit has the raid as an event, with its players, marked cleared.

**If nobody is listed in the raid,** it marks who is inside with a status HWM doesn't know. Look at your own statuses inside, look up the one everyone has, and:

**Open** `Game/Activities/FieldOps/FieldOpReader.cs`

Find:

```csharp
    private static uint[] InsideRaidStatusIds { get; } = [HoofingItStatusId];
```

Change it to:

```csharp
    private static uint[] InsideRaidStatusIds { get; } = [HoofingItStatusId, 5900];
```

## New notorious monster

It is saved with the name of its FATE. To show the monster's name, look up the FATE and the monster.

**Open** `Processing/Activities/FieldOps/NotoriousMonsters.cs`

Find:

```csharp
        [1423] = [8061], [1424] = [8060],
```

Add under it, FATE first:

```csharp
        [2112] = [15003],
```

[Build](#build).

## New phantom job

It works from the first day, and its short name is made from its last word, such as pPRE. For a nicer one:

**Open** `Processing/Activities/FieldOps/PhantomJobs.cs`

Find:

```csharp
"pSMN", "pBLU", "pRDM", "pNEC",
```

Add under it. They are in the game's order, so new ones only go at the end:

```csharp
        "pPTD",
```

[Build](#build).

## New field op

A whole new one, like the Occult Crescent was. HWM knows it is a field op by how many people fit in it, and uses your field op settings. Its critical engagements, raids and phantom jobs work if they are built like today's.

**1. Add its duty type.** The test printed the number.

**Open** `Processing/Activities/Duties/DutyCategories.cs`

Find:

```csharp
    private const uint OccultCrescentType = 38;
```

Add under it:

```csharp
    private const uint FrontierType = 42;
```

Find:

```csharp
            EurekaType or BozjaType or OccultCrescentType => DutyCategory.FieldOperation,
```

Change it to:

```csharp
            EurekaType or BozjaType or OccultCrescentType or FrontierType => DutyCategory.FieldOperation,
```

**2. Its lobby's icon,** for the town you enter from, like the Phantom Village. Look up its zone.

**Open** `Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs`

Find:

```csharp
    private const uint PhantomVillageId = 1278;
```

Add under it:

```csharp
    private const uint FrontierLobbyId = 1430;
    private const uint FrontierContentType = 42;
```

Find:

```csharp
        if (area.RowId == GangosId || area.RowId == PhantomVillageId)
```

Add above it:

```csharp
        if (area.RowId == FrontierLobbyId)
        {
            return (TagIconType.Game, DutyTypeIcon(FrontierContentType), FieldOpUiColor);
        }

```

[Build](#build).

**Check:** one visit with an engagement, a raid and a job change. Each engagement is an event with its people.

**What may be missing,** and is more than a line:

- Fights that aren't the game's usual critical engagements need reading in `Game/Activities/FieldOps/FieldOpReader.cs` (Read).
- If you join fights by a status, like in Bozja, that is `BozjaJoinedStatusIds` in the same file.
- Jobs of its own that aren't phantom jobs need their own version of `Processing/Activities/FieldOps/PhantomJobs.cs`.

## New duty type

For a kind of duty the game never had. It is saved under Other from the first day, clears included. After this it has its own name, settings and filter, and the runs you already have move there too.

**1. [Add two texts](#add-a-text):**

| Name | Value | Comment |
|---|---|---|
| ExpeditionDutyType | Expeditions | A duty type, shown in filters and settings. |
| AnyExpedition | any Expedition | Used in the description of a nameplate mark, after a number of clears. |

**2. Add the type.**

**Open** `DataModels/Activities/Duties/DutyCategory.cs`

Find:

```csharp
    FierceRaid,
```

Add under it. It has to be the last one, or everyone's settings get mixed up:

```csharp
    Expedition,
```

**3. Recognize and name it.** The test printed the number.

**Open** `Processing/Activities/Duties/DutyCategories.cs`

Find:

```csharp
    private const uint CrucibleType = 40;
```

Add under it:

```csharp
    private const uint ExpeditionType = 41;
```

Find:

```csharp
            DutyCategory.Crucible => Language.CrucibleOfTheUnbroken,
```

Add under it:

```csharp
            DutyCategory.Expedition => Language.ExpeditionDutyType,
```

Find:

```csharp
            DutyCategory.Crucible => CrucibleType,
```

Add under it:

```csharp
            DutyCategory.Expedition => ExpeditionType,
```

Find:

```csharp
            CrucibleType => DutyCategory.Crucible,
```

Add under it:

```csharp
            ExpeditionType => DutyCategory.Expedition,
```

**4. Its text in nameplate marks.**

**Open** `Processing/Players/PlayerIdentifiers/NameplateMarks/MarkRuleDescription.cs`

Find:

```csharp
            DutyCategory.Crucible => Language.AnyCrucibleBoard,
```

Add under it:

```csharp
            DutyCategory.Expedition => Language.AnyExpedition,
```

**5. Its color.** Pick one with `/xldata`, UIColor.

**Open** `Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs`

Find:

```csharp
    private const uint CrucibleContentType = 40;
```

Add under it:

```csharp
    private const uint ExpeditionContentType = 41;
```

Find:

```csharp
        [CrucibleContentType] = 59,
```

Add under it:

```csharp
        [ExpeditionContentType] = 517,
```

**6. Only if one of these is true.** The lists are at the top of `Processing/Activities/Duties/DutyCategories.cs`. Add `DutyCategory.Expedition` to the end of the list:

| If | List |
|---|---|
| It can't be cleared | `TypesWithoutClears` |
| Leaving early means nothing there | `TypesWithoutMarkers` |

[Build](#build).

**Check:** run it once. It has its own duty type in the Encounters list, and is in the filter and in settings.

**Solo content** can stay under Other. Then do only this, and the test stops naming it. In `Processing/Activities/Duties/DutyCategories.cs`, find:

```csharp
    private static HashSet<uint> TypesLeftAsOther { get; } = [0, 7, 20, 22, 27];
```

and change it to:

```csharp
    private static HashSet<uint> TypesLeftAsOther { get; } = [0, 7, 20, 22, 27, 43];
```

## New role

A new job needs nothing. This is only for a kind of role next to tank, healer, melee, caster and physical ranged. The test says which number it has.

**1. [Add a text](#add-a-text):**

| Name | Value | Comment |
|---|---|---|
| SupportRole | Support | Job role, shown as a heading above its classes on the player page |

**2. Open** `Game/Sheets/JobRoleLookup.cs`

Find:

```csharp
    private const byte HealerRole = 4;
```

Add under it:

```csharp
    private const byte SupportRole = 5;
```

Find:

```csharp
JobRole.Caster, JobRole.PhysicalRanged];
```

Change it to:

```csharp
JobRole.Caster, JobRole.PhysicalRanged, JobRole.Support];
```

Find:

```csharp
            JobRole.PhysicalRanged => Language.PhysicalRangedRole,
```

Add under it:

```csharp
            JobRole.Support => Language.SupportRole,
```

Find:

```csharp
            HealerRole => JobRole.Healer,
```

Add under it:

```csharp
            SupportRole => JobRole.Support,
```

Find:

```csharp
    Caster,
```

Add under it:

```csharp
    Support,
```

[Build](#build). It has the color of the damage roles.

**Check:** meet someone on it and hover their classes on the player page.

## Evolved and Reborn jobs

Square Enix says each of today's jobs gets two modes you can switch outside of battle, with the same level and gear. The new jobs only have Evolved. So HWM should count a job once, and it won't know the mode.

**Check which way it went** on patch day:

```powershell
dotnet run --project tools/ProcessingTests -- find "paladin"
```

- **Paladin is under Classes once:** it is a mode, as announced. Do nothing.
- **Paladin is there twice:** the game made them separate jobs, and HWM counts them as two. To count them as one:

**Open** `Game/Sheets/JobRoleLookup.cs`

Find:

```csharp
    public static uint ResolveJob(uint class_job_id) => JobByBaseClass.GetValueOrDefault(class_job_id, class_job_id);
```

Change it to have a line for each pair, the new number first:

```csharp
    public static uint ResolveJob(uint class_job_id)
    {
        return class_job_id switch
        {
            46 => 19,
            47 => 20,
            _ => JobByBaseClass.GetValueOrDefault(class_job_id, class_job_id),
        };
    }
```

[Build](#build).

Showing someone's mode can only be planned once they are in the game and we see whether the game tells you other players' modes.

## New gender option

A race getting its missing gender needs nothing. This is for a third option. Until then the player page says N/A, and the search calls it male.

**1. [Add a text](#add-a-text):**

| Name | Value | Comment |
|---|---|---|
| OtherGender | Other | A character's gender, for searching players. Use the game's word. |

**2. Open** `DataModels/Players/Player.cs`

Find:

```csharp
        return this.IsFemale ? Language.Female : Language.Male;
```

Change it to:

```csharp
        return CharacterAppearance.Read(this.Customize).Gender switch
        {
            0 => Language.Male,
            1 => Language.Female,
            _ => Language.OtherGender,
        };
```

**3. Open** `Frontend/Windows/Pages/Players/PlayerPage/PlayerViewMapper.cs`

Find:

```csharp
            1 => $"{race.FeminineName} {FemaleSymbol}",
```

Add under it:

```csharp
            2 => race.MasculineName,
```

[Build](#build).

## New Party Finder category

New duties need nothing. This is for a new category in the list on the left of Party Finder, when each of its listings is for one duty. The test names it.

**Open** `Game/Activities/Duties/PartyFinder/PartyFinderListing.cs`

Find:

```csharp
        AgentLookingForGroup.DutyCategory.PvP |
```

Add under it, with the name from the test:

```csharp
        AgentLookingForGroup.DutyCategory.NewCategory |
```

[Build](#build).

**Check:** join a party from that category and do the duty. The run has a Party Finder pill.

If its listings aren't for one duty, add it to `PartyFinderWithoutOneDuty` in `tools/ProcessingTests/Tests/NewContentTests.cs` instead.

## New way to meet people

Something that is neither a duty nor any of today's kinds, the way FATEs once were. GATEs on the Gold Saucer floor would be one.

This is days of work, so it is a list of what to build and not steps to copy. FATEs are the example. Search the code for `IsFateFarm`: every place it appears needs an answer for the new kind.

1. **Decide the rules:** when you count as there, who counts as there with you, when it starts and ends, and what makes two of them one meeting.
2. **Read it from the game:** a new reader in `Game/Activities`, passed on by `Game/Players/TrackingFrameWatcher.cs`.
3. **Work out what happened:** two classes in `Processing/Activities`, like `Processing/Activities/Fates/FateService.cs` and `Processing/Activities/Fates/FateSaver.cs`, called from `Processing/Players/PlayerTrackingService.cs`.
4. **Save it:** [change the database](#change-the-database), then `DataModels/Encounters/Encounter.cs`, `Database/Mappings/Encounters/EncounterMappingProfile.cs` and every query with `fate_farm` in it.
5. **Count it:** a [duty type](#new-duty-type), also in `OfEncounter`, and `Processing/Encounters/EncounterTallyService.cs`.
6. **Show it:** a page picked in `Frontend/Windows/Pages/Encounters/EncounterPage/EncounterPage.cs` (PageFor), its rows in the lists, and a setting to turn it off.
7. **Test it:** copy a few from `tools/ProcessingTests/Tests/OverworldTests.cs`.

A new kind of interaction, next to emotes, starts in `DataModels/Activities/Interactions/InteractionKind.cs`. A new social list starts in `DataModels/SocialLists/SocialListType.cs`.

## Change the database

1. Copy `data.db` from `%AppData%\XIVLauncher\pluginConfigs\HaveWeMet` somewhere safe.
2. In `Database/Migrations`, look at the last file. Make a new one with the next number, such as M072_PretendColumn.cs.
3. Put this in it. The long number has to be higher than the one in the last file:

```csharp
using FluentMigrator;

namespace HaveWeMet;

[Migration(20270301000000)]
public class M072_PretendColumn : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up() => this.Execute.Sql("ALTER TABLE encounters ADD COLUMN pretend INTEGER NOT NULL DEFAULT 0");

    public override void Down()
    {
    }

    #endregion
}
```

HWM runs it once, the next time it loads. For a new table, copy `Database/Migrations/M064_FateFarms.cs`.

Never change a file there that has already run. Make another one.

## Try content that doesn't exist yet

The tests can install a made-up expansion, in memory only, and play through it:

```powershell
dotnet run --project tools/ProcessingTests -- patch
```

To add something to it, copy a line in `tools/ProcessingTests/PretendPatch.cs` and change its name, then copy a test in `tools/ProcessingTests/Tests/PretendPatchTests.cs`.

## What the tests can't see

These only show up while playing. The encounter is still saved, and part of it is missing:

- **A window with a new layout:** PvP results and ranks, Keybound Brawler scores, the deep dungeon save menu, Party Finder. `/xllog` says "Couldn't read".
- **A chat message with different numbers in it.**
- **Whether you count as there** in something new.
- **How it looks on screen.**

## Known gaps

- Ordinary FATEs in field ops aren't events. The people there are saved with the visit.
- GATEs on the Gold Saucer floor aren't saved.
- Ocean fishing and variant routes aren't told apart.
- Clans are saved but never shown.
- When a PvP results window can't be read, only a log line is left.
- Duty types and floor sets are read from English names, so other languages get some wrong.

## Keep this guide right

The style checker reads this guide too. It says when a file has moved, or when a line to find isn't there anymore. That also happens after you do a step that changes a line, so run it when you're done:

```powershell
dotnet run --project tools/HwmLint -- guide
```

To fix one, open the file it names, find where the line went, and copy the new line into the step.
