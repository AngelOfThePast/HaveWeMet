# Backlog

Everything left to build, roughly in priority order. Items leave once they're done. Things that are built and only need checking in game are under Needs Testing at the bottom.

Release comes once treasure dungeons and overworld tracking are both finished: tracking has to be in place before launch, while display features can follow.

1. **Treasure dungeons.** No completions for now. They have their own things worth tracking, but not their own tab; what exactly is still to be decided.
2. **Overworld tracking.**
   - **S ranks inside trains:** an S rank can be a mark on a hunt train, but a train is never part of an S rank. Today an S rank killed during a train only gets its own S rank event and isn't on the train's route. Work out how the two link after riding a train.
   - **RP limits** beyond Housing wards only.
   - **Fishing:** an overworld event for fishing together at the same spot (such as camping a big fish window). Probably detected as you and nearby players fishing at the same fishing hole. Mining and botany won't be tracked.
   - **Passersby rework:** keep far less and make what's kept matter.
     - **Nearby:** only people you know are saved for being near you. "Know" means anyone already in the database. Only add a narrower option if someone asks for one.
     - **Interactions skip that filter:** a stranger who interacts with you is saved. Emotes either way (aimed at you, or from you at them) are a setting, on by default, saved with what the emote was. Built, saving and showing.
     - **Each interaction is saved on its own** with its time, place and kind. Interactions are encounters of their own, apart from the visit, with their own player list.
     - **Interactions in Duties:** a toggle in Settings > Overworld > Interactions, off by default, that also saves emotes shared inside duties. Today emotes in duties are never saved. To decide: whether they get their own interaction or show on the run, and whether field operations count.
     - **Clean-up:** keep the setting that deletes empty visits. Hunts still take over their riders' meetings, but never their interactions.
3. **Faster, leaner player loading.** A refactor once the features are done. The player cache holds more than it needs, and anything stale is fixed by reloading every player (`PlayerDataService.RefreshAllPlayers`).
   - Keep only what lists, filters and nameplates need in the cache: id, name, world, last seen, group, tag ids.
   - Players hold tag ids, not full `Tag` copies, so renaming, recolouring or hiding a tag needs no player reload.
   - Deleting a tag removes its id from cached players.
   - Everything else (encounters, history, notes) loads when a player is opened.
   - Remove the full reloads from tag, group and player-default saves once nothing depends on them.
   - `player_tags` has no cascading foreign keys, so every delete path must clear its links explicitly.
4. **Seasonal event duty type.** Waits until an event with matched instanced duties comes back.
5. **Hunt bill portraits.** Twelve batches, one per expansion for A ranks and one for S ranks (SS ranks and their minions go with their S ranks); see HUNT_PORTRAITS.md. Mention AI-made art in the AI disclosure. Left:
   - ARR A ranks, ARR S ranks
   - HW A ranks, HW S ranks
   - SB A ranks, SB S ranks
   - ShB A ranks, ShB S ranks
   - EW A ranks, EW S ranks
   - DT S ranks
6. **Import ACT combat logs.** Fill in runs from before HWM, or from before it tracked something, using the logs of anyone who already has ACT. Worked by hand on our own data on 2026-12-16: deaths, wipes and clears matched HWM exactly on 19 UCoB runs, and the furthest pull on 17.
   - **Fill in runs HWM already has:** only blanks (deaths, wipes, clears, furthest pull), never over what HWM recorded, after a backup.
   - **Rebuild runs from before HWM was installed:** not tried yet. Work out whether the logs say enough about who was there (name, world, job), and how those players link up with ones met later, since the logs have no content IDs.
   - **What the logs have:** zone changes (01), players and enemies (03), deaths (25), wipes and clears (33), targetable changes (34), HP (24, 37) and in combat (260, which comes from OverlayPlugin, so plain ACT logs may lack it). They have no Party Finder messages.
   - **To decide:** where the button lives, how to find the log folder (including IINACT and FFLogs archives), and how to read logs over 1 GB without slowing the game.

## Before Release

- **Strip nameplates and alerts.** HWM is lazy player memory: nothing pushed at you in the moment. Drop their columns in a migration.
- **Remove the raid status probe** and the dead "Entering X()" log lines.
- **Work on non-English clients.** Duty types are recognized by English words in duty names ("(Extreme)", "(Savage)", "Delubrum Reginae"), so 97 or 98 duties get the wrong type in Japanese, French and German. Deep dungeon floor sets are read from names like "(Floors 1-10)", which fails for all 50 in Japanese, 30 in French and 15 in German. Not being worked on now, since other languages can't be tested here. Plain game IDs cover only part of it: Delubrum Reginae (territory use 52 and 53) and deep dungeon floor sets (place name plus content ID order) work, Savage raids need a list of `ContentUICategory` IDs that grows every expansion, and nothing marks older Extreme trials. Handle with care.
- **Translations.** On hold for the same reason. `TRANSLATION.md` lists all player-facing text with its meaning and official FF14 match. Once the wording settles: move the hardcoded text into `Language.resx`, fix the glued-together sentences, then translate Japanese, French and German first and have a native player check each.
- **Remove unused strings** and PlayerTrack's leftover XML docs.
- **Leave PlayerTrack behind:** drop `LegacyDataImporter` and the other PlayerTrack items; HWM won't import PlayerTrack data.
- **Squash every migration into one,** as the last step after all other schema changes. Mark it as applied in your own data.db first.
- **README finishing touches** (screenshots with names hidden, install steps, anything tracked since the rewrite), and the **AI disclosure** block (your own words).

## Stretch Goals

- **Automatic tags.** Tags handed out by settings and thresholds (seen often, cleared together and so on), so the data is useful without anyone changing settings. Completion Tags already hands out tags on a completion; what's left is threshold tags and ones that work without any setup.
- **Backfill from FFLogs.** Fill in blanks on old raid runs (deaths, wipes, clears, furthest pull) from uploaded logs, including ones other party members uploaded. Not tested. Off by default, since it sends your character name and world to FFLogs, and each person needs their own free API key. Shares the "only fill in blanks" step with the ACT import (item 6).

## Needs Testing

- **Tyfts ending a train:** 5 tyfts and the party disbanding end a train. Tyfts in shout, yell, say, party and alliance chat count, your own included; the log has a line for each one heard.
- **Gates on hunt trains:** the train maps, teleports and path are done. Still to check on a live train: walking in through a gate or zone border, or using a gate inside a zone like the ones in the Tempest, should be caught on its own, show the gate icon and start the path there. The log has a `[HuntTrain] You came in through` line each time.
- **FATEs:** fighting FATEs alone, a failed one and one entry across two zones all work. Still to check: someone you know joining a FATE with you (once in Times Seen for the whole entry), a hand-in FATE, the same FATE twice (the count above its marker should go up), standing in the circle without joining in (should save nothing), and a new entry starting after 2 hours without one. The log has `[Fate]` lines for joining and saving.
- **Emotes:** with Save Emotes on, an emote aimed at you or by you at a player is saved to an interaction, an encounter of its own apart from the visit, with its time and spot; each person gets one interaction until you leave the area, enter a duty or log out; with Group Interactions on (the default), two people who each share an emote with you and one with each other, in any order, are merged into one, and coming back starts a new one (houses count as their ward, inns as their city; a plugin reload on the spot carries on). Emotes in duties and field operations are never saved, with or without a chat line. Strangers are saved by it, at any distance. The log has a `[Interactions] Saved emote` line each time. The same emote repeated before the first one ends counts once. Once two people have shared an aimed emote, one used with no target (or on yourself) joins the interaction of the last person its user aimed at, so yours goes to whoever you last aimed at, while they are still nearby, and theirs is only saved if they last aimed at you (or at someone in the same group interaction). Someone who has not aimed at anyone yet counts as last talking to whoever aimed at them first. With Group Interactions on, once you have an interaction with someone, the emotes they share with other people (aimed, or with no target afterwards) are held in memory until you leave the area; if you end up in one group with that other person, they are added at their original times, and later ones are saved as they happen. Check it: wave with A, have A and B wave at each other and play dead, then wave with B; the merged interaction should list all of it in order. Emotes without a chat line of their own, such as /sit and /changepose, never count. Check it: wave with A, then B, then play dead with no target; it should show under B as "You play dead." Then have B wave at C and both play dead; A's should show and B's should not. Hunts never take over a meeting with an emote in it. Interactions are separate from passersby: they save anywhere in the overworld with Track Passersby on or off, a stranger is saved by the interaction without being added to the visit, and a person met both ways in one visit counts once in the overworld count. When a zone visit was saved, its page has an Interactions tab (one row per interaction: time, who with, emote count), and the interaction links its time to the session and its area to the visit. An interaction is titled with its time and the player (or Group) and opens to an Interactions tab, plus a Players tab when it has more than one player (time range, area and server on top, then the emote icon with its command, such as /wave, on hover, mirrored when the other player used it, sorted oldest first (the default) or newest first by a dropdown, and the game's own sentence, such as "You wave to ...", with the Sneak icon and "Emote message hidden" on hover when no chat line was printed; a click opens the player), inside an Interactions pill above the passersby on a player's Overworld tab, one row per interaction with its area (a click opens it), under Interactions in the Overworld dropdown, and in the Sessions timeline.
- **NM and CE rejoin:** stepping out of an NM or CE circle and back in within 15 minutes, in the same instance, should keep one event instead of two. Leaving the instance, merging the visit or killing the NM should still start a new event. NMs should be saved as cleared once their monster dies.
- **Party Finder:** the message, tags, leader PF icon, condition icons and the button on alliance listings all work. Still to check: the listing is forgotten after a different duty, a disband or leaving the party (10 seconds alone, loading screens don't count); a PvP match with a listing gets the Party Finder tab; JEDF shows on a run saved from now on; whether your own listing clears after it fills or is cancelled (`OwnListingId`); and which duty IDs deep dungeon and field op listings use. The log has a `[PartyFinder]` line for each listing joined and saved.
- **Merging field op visits:** merging a finished visit worked live. Still to check: "Merge with Previous Visit" on the visit you're still inside, which should keep recording into the older visit, keep every event and player, add up deaths, and count each player once in Times Seen.
- **Player list job icon in field ops:** with the list icon on Most Seen Job or Last Seen Job, a player who joins a CE, FATE or NM with you should get their field op job counted straight away (once per job per visit) and the icon should update without a reload.
- **Field op raid clears:** the Forked Tower (final boss death, or a tomestone or obol reward) should mark the raid cleared on its own. Castrum Lacus Litore and the Baldesion Arsenal already did live; the Dalriada uses the same mettle and boss signals.
- **Forked Tower: Blood and Magic (Extreme):** read the Resurrection Restricted ID from the temporary Raid Probe log, then remove `RaidStatusProbe.cs`.
- **Field op raids in the encounter list:** confirmed for the Bozja raids, the Baldesion Arsenal and the Forked Tower: Magic; check the Forked Tower: Blood opens straight to its raid too.
