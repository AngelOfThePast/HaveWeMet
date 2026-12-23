# Have We Met? text for translators

Every piece of English text players can see in Have We Met? (HWM), what it means, and whether Final Fantasy XIV already has an official word for it.

718 entries: **134** have an official match, **45** are close to one, and **539** are HWM's own wording.

## How to read it

- **Yes**: the game uses this term for the same thing. Use the game's word.
- **Close**: the game has a related term, shown in quotes. The translations are for *that* term, so use them as a base and don't copy them as they are.
- **No**: HWM's own wording, or the game's word means something else. Translate it from the explanation.
- **Empty cell**: the game has no usable text in that language, often because the Japanese client shows that label in English.

The Japanese, French and German text was copied from the game's own files. Capital letters may need to change to fit a button or a sentence.

## Rules

- Keep `{0}`, `{1}` and anything else in curly brackets exactly as written. HWM fills in names and numbers there. They can move within the sentence.
- Keep buttons and column headings short.
- When help text mentions a setting by name, use the same words as that setting's own translation.
- "You" is the person using HWM. "Player" is someone they met.

## Already translated by the game

These come from the game in the player's own language, so they aren't listed: job names, duty names, zone names, worlds, races, FATEs, notorious monsters, critical engagements, Grand Companies and most duty type headings.

## Can wait

The nameplate and alert settings are planned to be removed before release, so leave those entries for last.

## To fix in the code first

- **Duty types are recognized by English words.** HWM looks for "(Extreme)", "(Savage)" and "Delubrum Reginae" in duty names. On Japanese, French and German clients, 97 or 98 duties get the wrong type, such as old extreme trials counting as normal trials.
- **Deep dungeon floors are read from English-style names.** HWM looks for "(Floors 1-10)". It can read all 50 floor sets in English, 35 in German, 20 in French and none in Japanese, so deep dungeon runs break there.
- **Most of this text is written straight into the code.** It has to move into `Language.resx` before it can be translated.
- **Word order is fixed in some places.** "3h ago", "Return to (duty)", "High-end (type)", "(name) is nearby." and "(name) default" are glued together in English order. Each needs to become one sentence with a `{0}`.
- **Plurals are English.** HWM makes a duty type singular by cutting off the last "s", and only knows "1 player" and "{0} players".
- **Default tags are saved in the database.** Markers, medals and other default tags keep the language they were created in.

## Buttons and common words

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Save | Button that stores the changes on this page. | Yes | 保存 | Enregistrer | Speichern |
| Cancel | Button that closes a question without doing anything. | Yes | キャンセル | Annuler | Abbrechen |
| OK | Button that confirms. | Yes | OK | OK | Ok |
| Yes | Answer to a yes/no question. | Yes |  | Oui | Ja |
| No | Answer to a yes/no question. | Yes | いいえ | Non | Nein |
| Delete | Button that permanently removes something. | Yes |  | Supprimer | Löschen |
| Delete? | Short "are you sure" before deleting. | No |  |  |  |
| Merge | Button that joins two visits into one. | No |  |  |  |
| Restore | Button that puts settings back to their defaults. | Yes | 復元 | Restaurer | Wiederherstellen |
| Reset | Button that puts a value back to its default. | Yes | リセット | Réinitialiser | Zurücksetzen |
| Rename | Button that changes a group's name. | Yes | 名称を変更する | Renommer | Umbenennen |
| Remove All | Button: take every player out of the groups this setting added them to. | Yes | 登録をすべて解除 | Tout retirer | Alle entfernen |
| Hide | Menu action: stop showing this tag on this player. An action, not a state. | Yes | 表示しない | Cacher | Verbergen |
| Unhide | Menu action: show a hidden tag again. Opposite of "Hide". | No |  |  |  |
| Hidden | State: things that exist but aren't shown. Also a choice meaning "don't show the time". | No |  |  |  |
| Close | Closes the window. German "Beenden" means quit, so "Schließen" fits better. | Yes | 閉じる | Fermer | Beenden |
| Minimize | Shrinks the window to its title bar. | No |  |  |  |
| Expand | Brings a minimized window back to full size. | No |  |  |  |
| Search | Heading or button for searching. | Yes | 検索 | Rechercher | Suche |
| None | Nothing is selected, or a list is empty. | Yes | なし | Aucun |  |
| Empty | An icon slot with nothing in it. | No |  |  |  |
| All | Filter choice: no filtering. | Yes | すべて | Tous | Alle |
| Other | Everything that fits no other kind. | Yes | その他 | Autres | Andere |
| Unknown | HWM doesn't have this information. | Yes |  | Inconnu | Unbekannt |
| N/A | Not available: there is nothing to show here. | No |  |  |  |
| Name | The name of a player or a tag. The Japanese is "character name", so it doesn't fit a tag. | Yes | キャラクター名 | Nom | Name |
| Description | What a tag means. Shown when you hover the tag. | No |  |  |  |
| Color | A color setting. | Yes | カラー | Couleur | Farbe |
| Icon | A small picture shown beside a name or tag. | No |  |  |  |
| Icons | Settings page for choosing which icons can be used. | No |  |  |  |
| Type | Column: what kind of event or backup this is. | Yes | タイプ | Type | Typ |
| Time | Column: the time of day something happened, not how long it took. | No |  |  |  |
| Date | The date something happened. | Yes | 日付 | Date | Datum |
| Status | Where a deep dungeon run stands: ongoing, completed or abandoned. Not a status effect. | No |  |  |  |
| Size | File size of a backup. | Yes | サイズ | Taille | Größe |
| Duration | How long the encounter lasted. | No |  |  |  |
| Started | When the run or encounter began. | No |  |  |  |
| Created | When a backup was made. | No |  |  |  |
| Actions | Things you can do to a backup or player. Not combat actions. | No |  |  |  |
| Result | How the encounter or match ended. | No |  |  |  |
| Settings | Opens HWM's settings. | Yes | 設定 | Paramètres | Einstellungen |
| General | Heading for general settings. | Yes | 全般 | Général | Allgemein |
| Display | Heading for how a player looks in the list. Not a monitor. | Yes | 表示 | Affichage | Anzeige |
| Alerts | Heading for notifications about a player. | No |  |  |  |
| Confirmation | Title of an "are you sure" window. | No |  |  |  |
| Are you sure you want to proceed? | Asked before something that can't be undone. | No |  |  |  |
| Execute | Runs the typed database query. For advanced users. | Yes | 実行 | Exécuter | Ausführen |
| Copy to Clipboard | Copies text. | Yes | クリップボードにコピーする | Copier dans le presse-papiers | In die Zwischenablage kopieren |

## Core HWM ideas

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Have We Met? | The plugin's name, and the question it answers. Keep it in English as a name. | No |  |  |  |
| Have We Met | The plugin's name without the question mark, used as the window name. | No |  |  |  |
| Have we met? | Button on a Party Finder listing. Here it is a real question and can be translated. | No |  |  |  |
| Show the players in this listing that you've met. | Help for the Party Finder button. | No |  |  |  |
| Show/Hide Have We Met | Help for the /hwm command. | No |  |  |  |
| {0} (Not Yet) | Right-click menu. {0} is "Have We Met?". You have never met this player. | No |  |  |  |
| {0} (once) | Right-click menu. You've met this player one time. | No |  |  |  |
| {0} ({1} times) | Right-click menu. {1} is how many times you've met. | No |  |  |  |
| Encounter | One time you were in a duty, match or zone with other players. HWM's most important word: pick one translation and use it everywhere. Not a battle or a boss. | No |  |  |  |
| Encounters | More than one encounter. Also the page that lists them. | No |  |  |  |
| Add Encounters | Setting: save encounters in this kind of area. | No |  |  |  |
| Add Players | Setting: save players met in this kind of area. | No |  |  |  |
| Players | More than one player. Also the page that lists them. | Yes | プレイヤー | Joueurs | Spieler |
| Players ({count}) | Heading with the number of players. | Yes | プレイヤー | Joueurs | Spieler |
| Player {playerId} | Stand-in name for a player HWM can't find, with a number. | Yes | プレイヤー | Joueur | Spieler |
| Character | One of your own characters. | Yes | キャラクター | Personnage | Charakter |
| My Characters | Page listing your own characters. | No |  |  |  |
| Groups | Sets of players you make yourself, such as "Static" or "Friends". Not a party. German "Gruppe" is the game's word for a party, so German needs a different word. | No |  |  |  |
| Group Name | The name of a player group. The game's "Group Name" is for friend list groups. | No |  |  |  |
| Tags | Small labels on players that say something at a glance. | No |  |  |  |
| Markers | Labels on one player in one encounter, such as "Left early". Not waymarks or target signs. | No |  |  |  |
| Medals | Awards for PvP results. HWM gives its own medals, but the game uses the same word on its PvP screens. | Yes | 所持メダル | Médailles | Medaillen |
| Notes | Your own private text about a player. | No |  |  |  |
| Run | One attempt at a deep dungeon, from its first floor set to its last. Not "running". | No |  |  |  |
| Events | Tab listing the critical engagements, notorious monsters and raids of one visit. Also a tracking choice: "only save players from events". Not seasonal events. | No |  |  |  |
| Duty | Any instanced content: dungeons, trials, raids and so on. | Yes | コンテンツ | Mission | Inhalt |
| Duties | More than one duty. Japanese has no separate plural. | Yes | コンテンツ | Missions | Inhalte |
| Job | A player's job. | Yes | ジョブ | Job | Job |
| Jobs | More than one job. Japanese has no separate plural. | Yes | ジョブ | Jobs | Jobs |
| Class | Column showing the jobs a player was on. HWM means "job" here, so translating it as "Job" is fine. | Yes | クラス | Classe | Klasse |
| Overworld | Open zones outside duties. | No |  |  |  |
| High End Duties | Tab with the hard duties you've done with a player. The game writes "High-end Duty". | Yes | 高難易度コンテンツ | Missions à difficulté élevée | Schwierige Inhalte |
| Regular Duties | Tab with every duty that is not high-end. | No |  |  |  |
| Party | The light or full party you're in. | Yes | パーティ | Équipe | Gruppe |
| Field Ops | Player slang for field operations: Eureka, Bozja and Occult Crescent. | Close: "Field Operations" | 特殊フィールド探索 | Missions d'exploration | Feldexkursion |
| PvP | Player versus player. French uses "JcJ". | Yes | PvP | JcJ | PvP |

## Player page

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Homeworld | The world a player belongs to. The game writes "Home World". | Yes | ホームワールド | Monde d'origine | Stammwelt |
| Player Info | Heading for basic facts about the player. | No |  |  |  |
| Player Stats | Heading for how often you've seen them. | No |  |  |  |
| First Seen | When you first met them. | No |  |  |  |
| Last Seen | When you last met them. | No |  |  |  |
| Last Location | Where you last met them. | No |  |  |  |
| Location | Where you met them. | No |  |  |  |
| Total Times Seen | How many encounters you've shared. | No |  |  |  |
| {player.SeenCount}x | Short for "5 times": a number, then "x". | No |  |  |  |
| Appearance | On a player: how the character looks. In settings: the light or dark look of the window. | Yes | 外観 | Apparence | Aussehen |
| Free Company | The player's free company. | Yes | フリーカンパニー | Compagnie libre | Freie Gesellschaft |
| FC | Short for Free Company. | No |  |  |  |
| Male | Character gender. | Yes | 男性 | Homme | Männlich |
| Female | Character gender. | Yes | 女性 | Femme | Weiblich |
| Ago | Column heading: how long ago something happened. | No |  |  |  |
| ago | Goes after a time: "3h ago". Word order problem, see the notes at the top. | No |  |  |  |
| from now | Goes after a time in the future: "3h from now". Word order problem. | No |  |  |  |
| Now | The player is here at this moment. | Yes | 今 | Maintenant | Jetzt |
| d | Short for days. Goes right after a number. | No |  |  |  |
| h | Short for hours. Goes right after a number. | Yes |  | h | h |
| m | Short for minutes. Goes right after a number. | Yes |  | m | m |
| B | Bytes. File size unit. | No |  |  |  |
| KB | Kilobytes. | No |  |  |  |
| MB | Megabytes. | No |  |  |  |
| GB | Gigabytes. | No |  |  |  |
| TB | Terabytes. | No |  |  |  |
| Previously known as {0} | The player's old name. | No |  |  |  |
| Previously on {0} | The player's old world. | No |  |  |  |
| Name@World | Column for a name and world written together. | No |  |  |  |
| No history found. | The player has no saved name, world or look changes. | No |  |  |  |
| Personal notes about this player | Grey hint in the empty notes box. | No |  |  |  |
| Groups are sets of players. Inherited groups come from defaults and list syncs and can't be removed here. | Help for a player's groups. "Inherited" means added by a setting, not by you. | No |  |  |  |
| Player Groups | Groups you put this player in yourself. | No |  |  |  |
| The groups you added this player to yourself. | Help for Player Groups. | No |  |  |  |
| Added by you | Heading: you added these yourself. | No |  |  |  |
| Inherited | Heading: added by a setting or a list, not by hand. | No |  |  |  |
| Remove from this group | Takes the player out of the group. | No |  |  |  |
| Add to this group yourself | Turns an inherited group into one you added, so it stays. | No |  |  |  |
| Tags are quick ways to recognize a player. Job and duty tags are added for you as you meet them; your own tags are added here. | Help for a player's tags. | No |  |  |  |
| Add Tags | Button to give the player tags. | No |  |  |  |
| The tags you added to this player yourself. | Help for Add Tags. | No |  |  |  |
| No tags here. | The tab is empty. | No |  |  |  |
| From:  | Comes before the list of settings that added a player to a group. | No |  |  |  |
| {LocationName((LocationType)source.SourceId)} default | Says which setting added this group: a duty, zone, mode or list name, then "default". The code has six versions of this. | No |  |  |  |
| {SocialListName(source.SourceId)} sync | Says a synced social list added this group: the list's name, then "sync". | No |  |  |  |
| Completed {DutyName((uint)source.SourceId)} | Says the group came from completing a duty: "Completed", then the duty's name. | No |  |  |  |
| Field Ops default | The group came from the field operations setting. | No |  |  |  |
| PvP default | The group came from the PvP setting. | No |  |  |  |
| A social list | Stand-in when the list no longer exists. | No |  |  |  |
| You haven't met this player yet. Their location is saved the first time you see them in a duty, field op or PvP match. | Hover text when there is no last location. | No |  |  |  |
| No location was saved the last time you saw this player. | Hover text when the location is missing. | No |  |  |  |
| Restore Player Defaults | Removes this player's own settings. | No |  |  |  |
| Removes this player's custom settings so they use their group and default settings again. | Help for Restore Player Defaults. | No |  |  |  |
| Delete player {0}? | {0} is the player's name. | No |  |  |  |
| Delete History | Button that deletes old names, worlds and looks. | No |  |  |  |
| Delete {0}'s name, world and appearance history? | {0} is the player's name. | No |  |  |  |
| Show top | How many of the people you've played with most to list. Followed by a number. | No |  |  |  |
| How many of the players you've run the most duties with on this character to list. | Help for Show top. | No |  |  |  |
| No players yet | The list is empty. | No |  |  |  |
| Delete {0}? This deletes the character and every encounter played on them, for everyone who was in them. | Deleting one of your own characters. A serious warning. | No |  |  |  |
| Are you sure? Most of what Have We Met? knows comes through your characters, so deleting {0} loses everything you saw and recorded on them. This can't be undone. | Second, stronger warning for the same thing. | No |  |  |  |
| Return to encounter | Button back to the encounter page. | No |  |  |  |
| Go back to the encounter you opened this player from. | Help for Return to encounter. | No |  |  |  |

## When you haven't met someone

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| You haven't officially met this person yet! | Friendly notice on a player HWM has never recorded meeting. | No |  |  |  |
| They're nearby, but your settings don't add players here. Turn on Add Players in Settings > What Counts as Meeting People > {0} to start meeting people like this. | A setting stops HWM from saving them. {0} is a settings tab. The setting names must match the real ones. | No |  |  |  |
| They're nearby, so they'll count as met as soon as Have We Met? sees them here. | They will be saved any moment. | No |  |  |  |
| You added them to Have We Met? in a situation where your settings don't add players. If you think you should have met them, check Settings > What Counts as Meeting People and make sure Add Players is set correctly! | You opened them by hand where players aren't saved. | No |  |  |  |
| They're nearby, but your Field Ops setting only adds party members. Party up, or change Add Players in Settings > What Counts as Meeting People > Field Ops to meet people like this. | Same idea, when only party members are saved. | No |  |  |  |
| They're nearby, but your Field Ops setting only adds players who join a CE, FATE or NM with you. Join one together, or set Add Players to Instance in Settings > What Counts as Meeting People > Field Ops to meet everyone in the zone. | Same idea, when only players at events are saved. CE is critical engagement, NM is notorious monster. | No |  |  |  |
| You've met this player once | Hover text on a name. | No |  |  |  |
| You've met this player {0} times | Hover text on a name. | No |  |  |  |

## Player list

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| All Players | Filter: everyone saved. | No |  |  |  |
| Current Party | Filter: people in your party now. | Close: "Party" | パーティ | Équipe | Gruppe |
| Recent Players | Filter: people who were near you recently. | No |  |  |  |
| Players by Group | Filter: choose a group. | No |  |  |  |
| Players by Tag | Filter: choose a tag. | No |  |  |  |
| High End Players | Filter: people you've done high-end duties with. | No |  |  |  |
| Regular Players | Filter: people you've done normal duties with. | No |  |  |  |
| Cleared Players | Filter: people you've completed a duty with. | No |  |  |  |
| Friends List | Filter: people on your friend list. | Yes | フレンドリスト | Liste d'amis | Freunde |
| Selected PF | Filter: people in the Party Finder listing you have open. PF is player slang for Party Finder. | Close: "Party Finder" | パーティ募集 | Recherche d'équipe | Gruppensuche |
| search players | Grey hint in the search box. | No |  |  |  |
| Add Player | Adds someone by hand. | No |  |  |  |
| Add player manually to your list. | Explains Add Player. | No |  |  |  |
| Player Name | Box for the name. | Yes | プレイヤー名 | Nom du joueur | Spieler |
| Player World | Box for the home world. | Close: "Home World" | ホームワールド | Monde d'origine | Stammwelt |
| Please enter a valid name. | Error when the name is wrong. | No |  |  |  |
| Please enter a world. | Error when no world is picked. | No |  |  |  |
| Player already exists. | Error when they're already saved. | No |  |  |  |
| Player added successfully. | It worked. | No |  |  |  |
| Open Player | Opens the player's page in HWM. | No |  |  |  |
| Close Player | Closes the player's page. | No |  |  |  |
| Examine Player | Opens the game's Examine window. | Close: "Examine" | 調べる | Examiner | Untersuchen |
| Target Player | Targets them in the game. | Close: "Target" | ターゲットする | Cibler | Anvisieren |
| Focus Target Player | Sets them as your focus target. | Close: "Focus Target" | フォーカスターゲット | Cible focalisée | Fokusziel |
| Open Player Plate | Opens their adventurer plate. | Close: "View Adventurer Plate" | アドベンチャラープレートを見る | Voir la carte de personnage | Abenteurerpass anzeigen |
| Assign Group | Menu: put this player in a group. | No |  |  |  |
| Assign Tag | Menu: give this player a tag. | No |  |  |  |
| Custom icon | You chose this icon yourself. | No |  |  |  |
| Most seen job | The job you've seen them on most. | No |  |  |  |
| Last seen job | The job you saw them on last. | No |  |  |  |
| Most seen duty type | The kind of duty you've shared most. | No |  |  |  |
| Last seen duty type | The kind of duty you shared last. | No |  |  |  |
| Recent job | Icon choice: the job you saw them on last. | No |  |  |  |
| Recent duty type | Icon choice: the kind of duty you shared last. | No |  |  |  |

## Encounter list and pages

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| All Encounters | Filter: no filtering. | No |  |  |  |
| Cleared | Filter: duties you completed. | No |  |  |  |
| High End | Filter: high-end duties only. | Close: "High-end Duty" | 高難易度コンテンツ | Missions à difficulté élevée | Schwierige Inhalte |
| By Duty Type | Filter: choose a kind of duty. | No |  |  |  |
| Solo | Filter: encounters with nobody else in them. | Yes | ソロ | Solo | Solo |
| Search encounters | Hint in the search box. | No |  |  |  |
| No encounters | The list is empty. | No |  |  |  |
| No encounters found. | Nothing matches. | No |  |  |  |
| Encounter not found. | The encounter was deleted. | No |  |  |  |
| Open encounter | Menu: open its page. | No |  |  |  |
| Completed | You finished the duty. Also the date a deep dungeon run was finished. | Close: "Duty Complete" | Complete! | Mission accomplie | Spielinhalt beendet |
| Not completed | You left or failed the duty. | No |  |  |  |
| Mark as completed | Changes the result by hand. | No |  |  |  |
| Mark as not completed | Changes it back. | No |  |  |  |
| Wipes | How many times the whole party died. Player slang. | No |  |  |  |
| Deaths | How many times a player died. | Close: "Times KO'd" | 戦闘不能数 | Morts | K. o. |
| Your Deaths | How many times you died. | Close: "Times KO'd" | 戦闘不能数 | Morts | K. o. |
| Your Job | The job you played. | No |  |  |  |
| Your Jobs | The jobs you played, if more than one. | No |  |  |  |
| Your Marker | The marker you got. | No |  |  |  |
| Your Markers | The markers you got, if more than one. | No |  |  |  |
| Assign Marker | Menu: give this player a marker yourself. | No |  |  |  |
| Return to  | Goes before a duty name: "Return to Eureka Hydatos". Word order problem. | No |  |  |  |
| Back to duties | Back to the player's duty list. | No |  |  |  |
| Return to this player's duty list. | Help for Back to duties. | No |  |  |  |
| Back to player | Back to the player's page. | No |  |  |  |
| Return to the player you opened this encounter from. | Help for Back to player. | No |  |  |  |
| Times Seen in Duty | How often you've met this player in this duty. | No |  |  |  |
| Duty Completions | How often you've completed this duty together. | No |  |  |  |
| Delete encounter | Menu: delete it. | No |  |  |  |
| Delete this encounter? | Question before deleting. | No |  |  |  |
| Delete this Encounter? This will delete it for everyone who was in it. | Question before deleting. It removes your own records of everyone there. It does nothing to other people's plugins. | No |  |  |  |
| Delete (this player only) | Removes the encounter from this player's record only. | No |  |  |  |
| Delete for everyone in this encounter | Removes the encounter from every player's record. | No |  |  |  |
| Delete this encounter for {0}? Everyone else keeps it. | {0} is the player's name. | No |  |  |  |
| Update party's display | Heading: change the color and icons of everyone in this party at once. | No |  |  |  |
| Player Settings | Tab for settings of the players in this encounter. | No |  |  |  |
| Groups to add everyone in this party to when you press Save. | Help for the groups box. | No |  |  |  |
| Tags to give everyone in this party when you press Save. | Help for the tags box. | No |  |  |  |
| Slot {slot} | Icon position, with its number. | No |  |  |  |
| Merge with Previous Visit | Joins this visit to a field operation zone with the one before it. A "visit" is one stay in the zone. | No |  |  |  |
| Join this visit and the one before it into a single visit. | Help for that button. | No |  |  |  |
| Merge this visit to {0} with the one before it? This can't be undone. | {0} is the zone's name. | No |  |  |  |
| Events ({count}) | Heading with the number of events. | No |  |  |  |
| No events were recorded on this visit. | The Events tab is empty. | No |  |  |  |
| Delete event | Menu: delete one event. | No |  |  |  |
| Delete this event? The visit and its players stay. | Question before deleting. | No |  |  |  |

## Deep dungeons

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Deep Dungeon | Palace of the Dead, Heaven-on-High and so on. | Yes | ディープダンジョン | Donjon sans fond | Tiefes Gewölbe |
| Deep Dungeon {deepDungeonId} | Stand-in for a deep dungeon HWM doesn't know, with a number. | Yes | ディープダンジョン | Donjon sans fond | Tiefes Gewölbe |
| Floor {0} | One floor of a deep dungeon. The game's French and German here mean "floor reached". | Close: "Floor" | 到達階数 | Étage atteint | Erreichte Ebene |
| Floor Set | Ten floors played in one go, such as 21-30. | No |  |  |  |
| Floor Sets | Tab listing them. | No |  |  |  |
| Floor Sets ({count}) | Heading with the number of floor sets. | No |  |  |  |
| Floor Reached | The highest floor of the run. The game's English is only "Floor", but its other languages all say "floor reached", so they fit well. | Close: "Floor" | 到達階数 | Étage atteint | Erreichte Ebene |
| Last Played | When this run or map was last played. | No |  |  |  |
| No floor sets were recorded on this run. | The tab is empty. | No |  |  |  |
| Delete floor set | Menu: delete one floor set. | No |  |  |  |
| Delete this floor set? It's the only one in the run, so the run is deleted too. | The whole run goes too. | No |  |  |  |
| Delete this floor set? The run stays. | Only this floor set goes. | No |  |  |  |
| PotD | Player short name. Use the local short name, or the full name. | Close: "The Palace of the Dead" | 死者の宮殿 | Palais des morts | Palast der Toten |
| HoH | Player short name. Use the local short name, or the full name. | Close: "Heaven-on-High" | アメノミハシラ | Pilier des Cieux | Himmelssäule |
| EO | Player short name. Use the local short name, or the full name. | Close: "Eureka Orthos" | オルト・エウレカ | Eurêka Orthos | Eureka Orthos |
| PT | Player short name. Use the local short name, or the full name. | Close: "Pilgrim's Traverse" | ピルグリム・トラバース | Sanctuaire des pèlerins | Pilgers Pfad |

## PvP

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Crystalline Conflict | 5v5 PvP mode. | Yes | クリスタルコンフリクト | Crystalline Conflict | Crystalline Conflict |
| Frontlines | Large PvP mode with three teams. The game says "Frontline". | Yes | フロントライン | Front | Front |
| Rival Wings | 24v24 PvP mode. The Japanese name is ライバルウィングズ, but only inside longer game text. | Yes |  | Ailes rivales | Stahlschwingen |
| {name} (Ranked) | A ranked Crystalline Conflict match: the map's name, then "(Ranked)". | Close: "Ranked Match" | ランクマッチ | Partie classée | Gewertetes Spiel |
| Astra | Crystalline Conflict team. | Yes | アストラ | Astra | Astra |
| Umbra | Crystalline Conflict team. | Yes | アンブラ | Umbra | Umbra |
| Falcons | Rival Wings team. | Yes | ファルコン | Faucons | Falken |
| Ravens | Rival Wings team. | Yes | レイヴン | Corbeaux | Raben |
| Team | A player's side in the match. Also a tracking choice: save everyone on your team. | Yes | チーム | Camp | Team |
| Team {team} | Stand-in when the team's name is unknown, with a number. | Yes | チーム | Camp | Team |
| Your Team | The side you were on. | Close: "Team" | チーム | Camp | Team |
| Enemy Team | The other side. | Yes |  | Équipe adverse | GEGNERISCHES TEAM |
| Match | Tracking choice: save everyone in the PvP match. | Yes | 対戦 | duel | Partie |
| K / D / A | Kills, deaths and assists. The game uses P/M/S in French and S/K/U in German. | Yes | K/D/A | P/M/S | S/K/U |
| K/D/A | The same, without spaces. | Yes | K/D/A | P/M/S | S/K/U |
| Your K / D / A | Your own numbers. | Close: "K/D/A" | K/D/A | P/M/S | S/K/U |
| Average K/D/A | The average over several matches. | Close: "K/D/A" | K/D/A | P/M/S | S/K/U |
| Damage Dealt | From the results screen. | Yes | 総与ダメージ量 | Dégâts infligés | Ausgeteilter Schaden |
| Damage to PCs | Damage to players. From the results screen. | Yes | 対人与ダメージ量 | Dégâts aux ennemis | Schaden an Gegnern |
| Damage to Other | Damage to anything that isn't a player. From the results screen. | Yes | 対物与ダメージ量 | Dégâts aux objets | Schaden an Objekten |
| Damage Taken | From the results screen. | Yes | 総被ダメージ量 | Dégâts subis | Erlittener Schaden |
| HP Restored | Healing done. From the results screen. | Yes | 総与ヒール量 | Soins | Geheilte LP |
| Occupations | How many times points were captured. | Yes | 拠点占拠回数 | Occupations | Eroberungen |
| Time on Crystal | Time spent moving the crystal. | Yes | 移送時間 | Temps | Zeit |
| Ceruleum | Fuel collected in Rival Wings. | Yes | 青燐水獲得量 | Céruleum | Erdseim |
| Tier | Ranked level, such as Gold 3. | Yes | 階級 | Échelon | Kampfklasse |
| Tier {Tier} {Rank} | Stand-in for a tier HWM doesn't know. | Yes | 階級 | Échelon | Kampfklasse |
| Unranked | No ranked tier yet. | No |  |  |  |
| Bronze | Ranked tier. | Yes | ブロンズ | Bronze | Bronze |
| Silver | Ranked tier. | Yes | シルバー | Argent | Silber |
| Gold | Ranked tier. | Yes | ゴールド | Or | Gold |
| Platinum | Ranked tier. | Yes | プラチナ | Platine | Platin |
| Diamond | Ranked tier. | Yes | ダイヤモンド | Diamant | Diamant |
| Crystal | Ranked tier. | Yes | クリスタル | Cristal | Kristall |
| Omega | Ranked tier. | Yes | オメガ | Oméga | Omega |
| Ultima | Ranked tier. | Yes | アルテマ | Ultima | Ultima |
| 1st | First place. | Yes | 1位 | 1er | 1. |
| 2nd | Second place. | Yes | 2位 | 2e | 2. |
| 3rd | Third place. | Yes | 3位 | 3e | 3. |
| Draw | Nobody won. | Yes | 引き分け | Ex æquo | Unentschieden |
| Draws | How many matches nobody won. | Yes | 引き分け | Ex æquo | Unentschieden |
| Winner | The team that won. | Close: "Victory" |  | Victoire | Sieg |
| Winners | Teams that won, if more than one. | Close: "Victory" |  | Victoire | Sieg |
| Placement | Column: first, second or third. | No |  |  |  |
| Placements | How often they came first, second and third. | No |  |  |  |
| Matches Played | How many matches you've shared. | Yes |  | Parties jouées | Anzahl Spiele |
| Map | The PvP map. | Yes | マップ | Carte | Karte |
| Sort By | Choose the order of the player list. | Close: "Sort" | 並べ替え | Changer l'ordre | Sortieren |
| Left Before | First line of a banner: "Left Before / Results Screen". Translate the two lines as one sentence. | No |  |  |  |
| Results Screen | Second line of that banner. | No |  |  |  |
| Could not collect match data | HWM missed the results screen. | No |  |  |  |
| Total Medals | All medals a player has earned. | Close: "Medals" | 所持メダル | Médailles | Medaillen |
| Hide Medals | Button: hide them on this match. | No |  |  |  |
| Show Medals | Button: show them again. Also a setting. | No |  |  |  |
| Hide medals on this match to see the scores on their own. | Help for Hide Medals. | No |  |  |  |
| Show medals on this match again. | Help for Show Medals. | No |  |  |  |
| Your Team Only | Button: only matches where they were on your side. | No |  |  |  |
| All Matches | Button: both sides again. | No |  |  |  |
| Only show matches where they were on your team. | Help for Your Team Only. | No |  |  |  |
| Show every match again, on either team. | Help for All Matches. | No |  |  |  |

## Roles, duty types and events

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Tank | Role. | Yes | タンク系 | Tank | Verteidiger |
| Healer | Role. | Yes |  | Soigneur | Heiler |
| Melee | Melee damage role. | Yes | 近接攻撃役 | Mêlée | Angreifer (Nah) |
| Caster | Magical ranged damage role. | Yes | 魔法攻撃役 | Attaquant magique | Magischer Fernkämpfer |
| Phys Ranged | Physical ranged damage role, shortened. | Close: "Physical Ranged DPS" | 遠隔物理DPS | DPS physique à distance | Physischer Fernkampf-Angreifer |
| Crafters | Disciples of the Hand. "Crafters" is player wording. | Yes | クラフター全般 | Artisans | Handwerker |
| Gatherers | Disciples of the Land. "Gatherers" is player wording. | Yes | ギャザラー | Disciples de la terre | Sammler |
| Phantom Jobs | Extra jobs in Occult Crescent. | Yes | サポートジョブ | Jobs de soutien | Phantomjobs |
| Dungeon | Duty type. | Yes | ダンジョン | Donjon | Dungeon |
| Guildhest | Duty type. | Yes | ギルドオーダー | Opération de guilde | Gildengeheiß |
| Trial | Duty type with one big boss. The game's text is the plural, "Trials". | Yes | 討伐・討滅戦 | Défis | Prüfungen |
| Extreme Trial | Harder trial. In duty names Japanese puts 極 in front and French adds "(extrême)". | Close: "Trials" | 討伐・討滅戦 | Défis | Prüfungen |
| Unreal Trial | Old extreme trial brought up to the current level. The Japanese name is 幻討滅戦, but only inside longer game text. | Close: "Unreal Trials" |  | Défis irréels | Traumprüfungen |
| Normal Raid | Duty type. | Yes | ノーマルレイド | Raids normaux | Normaler Raid |
| Savage Raid | Harder raid. In duty names Japanese adds 零式, French "(sadique)" and German "(episch)". | Close: "raid" | レイド | Raid | Raid |
| Alliance Raid | 24-player raid. | Yes | アライアンスレイド | raid en alliance | Allianz-Raid |
| Chaotic Alliance Raid | Harder 24-player raid. | Yes | 滅アライアンスレイド | raid en alliance chaotique | Chaotischer Allianz-Raid |
| Ultimate Raid | The hardest raids. The game's text is the plural, "Ultimate Raids". | Yes | 絶レイド | Raids fatals | Fatale Raids |
| Variant & Criterion | Variant and criterion dungeons. | Close: "V&C Dungeons" | 特殊ダンジョン探索 | Donjons spéciaux | Gewölbesuche |
| Treasure Dungeon | Dungeon opened by a treasure map. | Close: "Treasure Hunt" | トレジャーハント | Chasse aux trésors | Schatzsuche |
| Field Operation | Eureka, Bozja or Occult Crescent. The game's text is the plural, "Field Operations". | Yes | 特殊フィールド探索 | Missions d'exploration | Feldexkursion |
| Field Operation Raid | Large raid inside a field operation. | Close: "Field Operations" | 特殊フィールド探索 | Missions d'exploration | Feldexkursion |
| Field op raid | The same thing, in a tag description. | Close: "Field Operations" | 特殊フィールド探索 | Missions d'exploration | Feldexkursion |
| Gold Saucer | Duties in the Gold Saucer. | Yes | ゴールドソーサー | Gold Saucer | Gold Saucer |
| Ocean Fishing | Duty type. | Yes | オーシャンフィッシング | La pêche en mer | Auf großer Fahrt |
| Diadem | Gathering zone. | Yes | ディアデム諸島 | Diadème | Diadem |
| Other Duties | Duties the game gives no type. | No |  |  |  |
| FATE | Open zone event. | Yes | FATE | ALÉA | FATE |
| Notorious Monster | Special boss in Eureka, spawned through a FATE. | Yes | ノートリアスモンスター | Monstre célèbre | Notorisches Monster |
| Notorious monster | The same, in a tag description. | Yes | ノートリアスモンスター | Monstre célèbre | Notorisches Monster |
| Critical Engagement | Large fight in Bozja and Occult Crescent. | Yes | クリティカルエンゲージメント | affrontement crucial | Kritisches Gefecht |
| Critical engagement | The same, in a tag description. | Yes | クリティカルエンゲージメント | affrontement crucial | Kritisches Gefecht |
| Raid | A raid, when there's no better name. | Yes | レイド | Raid | Raid |
| The Baldesion Arsenal | Raid in Eureka Hydatos. | Yes | バルデシオンアーセナル | Arsenal de Baldesion | Baldesions Arsenal |
| Crucible of the Unbroken | Beastmaster content. | Yes | 闘獣練 | Dédale bestial | Brett der Bestie |
| High-end  | Goes before a duty type: "High-end Raid". Word order problem. | Close: "High-end Duty" | 高難易度コンテンツ | Missions à difficulté élevée | Schwierige Inhalte |
| Lvl.{0} - {1} | Level, then the dungeon's name. | No |  |  |  |

## Markers and medals

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Left early | Marker name. | No |  |  |  |
| Left before the duty was completed. | What Left early means. | No |  |  |  |
| First to leave | Marker name. | No |  |  |  |
| First to leave a duty that was never completed. | What First to leave means. | No |  |  |  |
| Floor wipe | Marker name. Deep dungeon. | No |  |  |  |
| The party wiped on this floor set. | The whole party died, so the floor set failed. | No |  |  |  |
| Ongoing | Deep dungeon run that can still be continued. | No |  |  |  |
| This deep dungeon run can still be continued. | What Ongoing means. | No |  |  |  |
| This deep dungeon run reached the top. | What Completed means on a run. Some deep dungeons go down, so "reached the end" is a safer translation. | No |  |  |  |
| Abandoned | Deep dungeon run whose save was deleted. | No |  |  |  |
| This deep dungeon run's save was deleted. | What Abandoned means. | No |  |  |  |
| Soup | Player slang for joining a Baldesion Arsenal raid late, through its support FATE. Ask a native player for the local slang, or translate it as "Support". | No |  |  |  |
| Joined the Baldesion Arsenal by felling Tristitia, weakening Absolute Virtue. | What Soup means. Official boss names: Tristitia is トリスティシア in Japanese and unchanged in French and German. Absolute Virtue is アブソリュートヴァーチュー, Vertu absolue and Absolute Tugend. | No |  |  |  |
| Team MVP | Medal. MVP is "most valuable player". | No |  |  |  |
| Best (kills + assists) / deaths on their team. | What Team MVP means. The / is a division sign. | No |  |  |  |
| Match MVP | Medal. | No |  |  |  |
| Best (kills + assists) / deaths in the match. | What Match MVP means. The / is a division sign. | No |  |  |  |
| PvP Legend | Medal. | No |  |  |  |
| Match MVP without dying. | What PvP Legend means. | No |  |  |  |
| PvP God | Medal. | No |  |  |  |
| Most kills + assists in the match without dying. | What PvP God means. | No |  |  |  |
| Battle Medic | Medal for healing. | No |  |  |  |
| Most HP restored on their team. | What Battle Medic means. | No |  |  |  |
| Top Battle Medic | Medal for healing. | No |  |  |  |
| Most HP restored in the match. | What Top Battle Medic means. | No |  |  |  |
| Guardian Angel | Medal for healing. The game has a title with this name, but it has nothing to do with this medal. | No |  |  |  |
| Most HP restored in the match without dying. | What Guardian Angel means. | No |  |  |  |
| Sturdy | Medal for taking damage. Means "tough". | No |  |  |  |
| Most damage taken per death on their team. | What Sturdy means. | No |  |  |  |
| Invincible | Medal for taking damage. | No |  |  |  |
| Most damage taken per death in the match. | What Invincible means. | No |  |  |  |
| Immortal | Medal for taking damage and not dying. | No |  |  |  |
| Most damage taken on their team without dying. | What Immortal means. | No |  |  |  |
| Killer | Medal for kills. Playful, not a criminal. | No |  |  |  |
| Most kills on their team. | What Killer means. | No |  |  |  |
| Top Killer | Medal for kills. | No |  |  |  |
| Most kills in the match. | What Top Killer means. | No |  |  |  |
| Assistant | Medal for assists. A pun: someone with many assists, not a secretary. | No |  |  |  |
| Most assists on their team. | What Assistant means. | No |  |  |  |
| Top Assistant | Medal for assists. | No |  |  |  |
| Most assists in the match. | What Top Assistant means. | No |  |  |  |
| Objective Leader | Medal for doing the map's goal. | No |  |  |  |
| Best at the map's objective on their team, such as time on the crystal or occupations. | What Objective Leader means. | No |  |  |  |

## Settings: pages and window

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Window | Settings page for HWM's window. | No |  |  |  |
| Integrations | Settings page for what HWM adds to the game's own menus. | No |  |  |  |
| Player Identifiers | Settings page for icons, tags and groups: the things that help you recognize a player. | No |  |  |  |
| Player Settings Defaults | Settings page: how every player looks unless changed. | No |  |  |  |
| What Counts as Meeting People | Settings page: what gets saved, and where. | No |  |  |  |
| Social List Settings | Settings page for friend list, free company and so on. | No |  |  |  |
| Data | Settings page for backups and deleting records. | No |  |  |  |
| Open Settings | Opens the settings. | No |  |  |  |
| Player List | Heading and tab for the list of players. | No |  |  |  |
| Encounter/Overworld List | Tab for settings of the encounter and Overworld lists. | No |  |  |  |
| Encounter page | Heading: settings for the page of one encounter. | No |  |  |  |
| Filter | Heading for filter settings. A thing, not the action. | No |  |  |  |
| List | Heading for list settings. | Yes | 一覧 | Liste | Liste |
| Rows | Heading: how each line of the list looks. | No |  |  |  |
| Style | Heading: how the window looks. | Yes | スタイル | Style | Stil |
| Theme | Color theme. | No |  |  |  |
| Dark | Dark look. | Yes | ダーク | Sombre | Dunkel |
| Light | Light look. The opposite of dark, not weight. | Yes | ライト | Clair | Hell |
| Dates and times | Heading. | No |  |  |  |
| Hover text | Heading: text that shows when the mouse is over something. | No |  |  |  |
| Year | Whether dates show the year. | Yes | 年 | Année | Jahr |
| Hide year | Choice for Year. | No |  |  |  |
| Show year | Choice for Year. | No |  |  |  |
| Show year if not this year | Choice for Year. | No |  |  |  |
| Date format | Order of day, month and year. | No |  |  |  |
| MM/DD/YYYY | Month, day, year. | No |  |  |  |
| DD/MM/YYYY | Day, month, year. | No |  |  |  |
| YYYY/MM/DD | Year, month, day. | No |  |  |  |
| Time format | 12 or 24 hour clock. | No |  |  |  |
| h:mm AM/PM | 12 hour clock. | No |  |  |  |
| HH:mm | 24 hour clock. | No |  |  |  |
| HH | Hour only. | No |  |  |  |
| Combine Windows | Setting. | No |  |  |  |
| Show the player list and details in one window instead of two. | Help for Combine Windows. | No |  |  |  |
| Lock Window Position | Setting. | No |  |  |  |
| Stops the window from being moved. | Help for Lock Window Position. | No |  |  |  |
| How Have We Met? looks and behaves: the window, theme and date formats, and what the player and encounter lists show, sort and hide. | Help for the Window settings page. | No |  |  |  |
| Where Have We Met? shows up in the game itself: the right-click menu on players and the Party Finder. | Help for the Integrations settings page. | No |  |  |  |
| The things that help you recognize someone at a glance: make and edit your groups, tags and icons. | Help for the Player Identifiers settings page. | No |  |  |  |
| The starting settings for every player, such as their name color and list icons. Groups and individual players can override them. | Help for the Player Settings Defaults page. | No |  |  |  |
| Who gets saved, and where: the overworld, PvP, duties and field operations. If someone is missing, or too many people are being saved, look here. | Help for the What Counts as Meeting People page. | No |  |  |  |
| Save people from your friend list, blacklist, free company and linkshells, even if you haven't met them, and turn those lists into groups. | Help for the Social List Settings page. | No |  |  |  |
| Look after what's been saved: delete records you don't want, and make or clean up backups. | Help for the Data settings page. | No |  |  |  |
| The color theme Have We Met? uses for its windows, buttons and headings. | Help for Theme. | No |  |  |  |
| Whether the windows are dark or light. | Help for Appearance. | No |  |  |  |
| How the year is shown in dates. | Help for Year. | No |  |  |  |
| The order dates are written in. | Help for Date format. | No |  |  |  |
| How times of day are written. | Help for Time format. | No |  |  |  |
| The color of this player's name in the player list and on encounter pages. | Help for Name Color. | No |  |  |  |
| Lock Window Size | Setting. | No |  |  |  |
| Stops the window from being resized. | Help for Lock Window Size. | No |  |  |  |
| Only Show Logged In | Setting. | No |  |  |  |
| Hides the window while you are not logged in to a character. | Help for Only Show Logged In. | No |  |  |  |
| Preserve Window State on Next Load | Setting. | No |  |  |  |
| Reopen the window in the same state the next time the game starts. | Help: opens as you left it. | No |  |  |  |
| Use CTRL + Enter For Newline | Setting for the notes box. Keep "CTRL + Enter". | No |  |  |  |
| In notes, use CTRL + Enter to start a new line. | Help for that setting. | No |  |  |  |
| Recent Players to Keep | Setting: a number. | No |  |  |  |
| How many players who have left your area stay in the Recent Players list. Players near you always show. | Help for Recent Players to Keep. | No |  |  |  |
| Show Player Filter | Setting. | No |  |  |  |
| Show the filter dropdown above the player list. | Help for Show Player Filter. | No |  |  |  |
| Show Player Count in Filter | Setting. | No |  |  |  |
| Show how many players match each filter. | Help for Show Player Count in Filter. | No |  |  |  |
| Show Search Box | Setting. | No |  |  |  |
| Show the search box above the player list. | Help for Show Search Box. | No |  |  |  |
| Search Type | Setting: how the search compares text. | No |  |  |  |
| How the search box matches player names. | Help for Search Type. | No |  |  |  |
| Contains | Search choice: the text is anywhere in the name. | No |  |  |  |
| Starts With | Search choice: the name begins with the text. | No |  |  |  |
| Exact | Search choice: the name is exactly the text. | No |  |  |  |
| Show Group Separator | Setting. | No |  |  |  |
| Draw a divider between groups in the player list. | Help: a line between groups. | No |  |  |  |
| Placement for players with no group | Setting: top or bottom of the list. | No |  |  |  |
| Where players without a group appear in the list. | Help for that setting. | No |  |  |  |
| Top | Above everyone else. | No |  |  |  |
| Bottom | Below everyone else. | No |  |  |  |
| Show Times Met on Hover | Setting. | No |  |  |  |
| Hovering a player's name in an encounter's player list says how many times you've met them. | Help for Show Times Met on Hover. | No |  |  |  |
| Show Encounter Filter | Setting. | No |  |  |  |
| Show the filter dropdown above the encounter list. | Help for Show Encounter Filter. | No |  |  |  |
| Show Encounter Count in Filter | Setting. | No |  |  |  |
| Show how many encounters match the filter. | Help for Show Encounter Count in Filter. | No |  |  |  |
| Show Encounter Search Box | Setting. | No |  |  |  |
| Show the search box above the encounter list. | Help for Show Encounter Search Box. | No |  |  |  |
| Encounter Search Type | Setting. | No |  |  |  |
| How the search box matches duty names. | Help for Encounter Search Type. | No |  |  |  |
| Display Your Character Name | Setting. | No |  |  |  |
| Show which of your characters played the encounter, above your job on the encounter page. | Help for Display Your Character Name. | No |  |  |  |
| Time Above Each Encounter | Setting: what time to show above each line. "Above" means the position on screen. | No |  |  |  |
| What to show above each encounter: nothing, the date and time it happened, or how long ago it was. | Help for Time Above Each Encounter. | No |  |  |  |
| Date and time | Choice for that setting. | No |  |  |  |
| Time ago | Choice for that setting: "3h ago" instead of a date. | No |  |  |  |
| Sort Order | Setting. | No |  |  |  |
| The order encounters are listed in. | Help for Sort Order. | No |  |  |  |
| Newest first | Choice for Sort Order. | No |  |  |  |
| Oldest first | Choice for Sort Order. | No |  |  |  |
| Alphabetical | Choice for Sort Order. | Yes | 名前順 | Alphabétique | Alphabetisch |
| Duty Types to Exclude | Setting. | No |  |  |  |
| Duty types that never appear in the encounter list. | Help for Duty Types to Exclude. | No |  |  |  |
| Add option to right-click menu | Setting. | No |  |  |  |
| Adds a "Have we met?" entry to the in-game player right-click menu that opens that player here. | Help for that setting. | No |  |  |  |
| Add button to Party Finder | Setting. | Close: "Party Finder" | パーティ募集 | Recherche d'équipe | Gruppensuche |
| Shows a "Have we met?" button on Party Finder listings that lists the players in that party. | Help for that setting. | No |  |  |  |

## Settings: how players look

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Default | Use the normal setting. Also a tab for the tags HWM comes with. | No |  |  |  |
| Custom | Tab for tags you made. | Yes | カスタム | Personnalisé | Individuell |
| Use default | Button: stop using a custom value. | No |  |  |  |
| Go back to {0}. | Help for Use default. {0} is where the value comes from, such as a group. | No |  |  |  |
| Name Color | Color of the player's name in the list. | No |  |  |  |
| Icon {0} | One of the icon slots. {0} is its number. | No |  |  |  |
| Shown before the player's name in the list. | Help for the icon slots. | No |  |  |  |
| Nameplate | The name above a character's head. The game's English is "Display Name Settings", but its Japanese and French already say "nameplate". | Close: "Display Name Settings" | ネームプレート設定 | Plaques de nom | Namensanzeige |
| Nameplate Color | Setting. | No |  |  |  |
| Nameplate Colors | Heading. | No |  |  |  |
| Nameplate Conditions | Heading: where the custom nameplate shows. | No |  |  |  |
| Nameplate Title | What shows in place of the character's title. | Close: "title" | 称号 | Titre | Titel |
| What the nameplate title shows for this player. | Help for Nameplate Title. | No |  |  |  |
| No Change | Choice: keep the game's title. | No |  |  |  |
| Custom Title | Choice: your own text as the title. | Close: "title" | 称号 | Titre | Titel |
| Use Nameplate Color | Setting. | No |  |  |  |
| Color the player's nameplate with their list color. | Help for Use Nameplate Color. | No |  |  |  |
| Use Nameplate Color if Dead | Setting. "Dead" means KO'd. | No |  |  |  |
| Keep the nameplate color while the player is down. | Help. "Down" means KO'd. | No |  |  |  |
| Show in Overworld | Setting. | No |  |  |  |
| Show the custom nameplate in the overworld. | Help for Show in Overworld. | No |  |  |  |
| Show in Content | Setting. "Content" means normal duties here. | No |  |  |  |
| Show the custom nameplate in duties. | Help for Show in Content. | No |  |  |  |
| Show in High End Content | Setting. Savage, extreme, ultimate and similar. | Close: "High-end Duty" | 高難易度コンテンツ | Missions à difficulté élevée | Schwierige Inhalte |
| Show the custom nameplate in high end duties. | Help for Show in High End Content. | No |  |  |  |
| Name Change Alert | Setting. | No |  |  |  |
| Alert you when this player changes their name. | Help for Name Change Alert. | No |  |  |  |
| World Transfer Alert | Setting. | No |  |  |  |
| Alert you when this player moves to another world. | Help. A permanent move, not a world visit. | No |  |  |  |
| Proximity Alert | Setting. "Proximity" means being near. | No |  |  |  |
| Alert you when this player comes near you. | Help for Proximity Alert. | No |  |  |  |
| is nearby. | Chat alert: goes after a player's name. Word order problem. | No |  |  |  |
| Saving player settings defaults updates every player who uses the default. Players with a custom setting that now matches the default go back to using it. | Help for Save on the defaults page. | No |  |  |  |

## Settings: groups and tags

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Manage | Tab: add, rename and delete groups. | No |  |  |  |
| Select Group | Choose which group's settings to change. | No |  |  |  |
| Saving group settings updates every player in this group who uses them. Players with a custom setting that now matches the group go back to using it. | Help for Save on the group page. | No |  |  |  |
| Players in a group use the group's settings instead of the defaults. A player in more than one group uses the settings of the highest priority group, the one nearest the top of Groups with settings on the Manage tab. A setting you change on the player themselves still wins. | Explains how group settings work. | No |  |  |  |
| Click the -> to give a group settings, and click the &lt;- to remove a group's settings. | Instruction. Keep the arrows. | No |  |  |  |
| Groups with settings | Heading: groups that change how their players look. | No |  |  |  |
| The top of the list is the highest priority. You can click and drag the = to change the priority of the groups. | Instruction. Keep the = sign. | No |  |  |  |
| Add Settings | Gives a group its own settings. | No |  |  |  |
| Remove Settings | Takes a group's settings away. | No |  |  |  |
| Reset Name | Puts an automatic group's name back. | No |  |  |  |
| Give this group settings | Help for the -> button. | No |  |  |  |
| Remove this group's settings | Help for the &lt;- button. | No |  |  |  |
| Drag to change priority | Help for the = handle. | No |  |  |  |
| Delete the settings for {0}? The group and its players stay. | {0} is the group's name. | No |  |  |  |
| Delete Settings | Button for that question. | No |  |  |  |
| Rename group | Title of the rename window. | Yes | グループ名変更 | Changer le nom du groupe | Gruppenname anpassen |
| Add group | Button. | No |  |  |  |
| enter a new group | Grey hint in the name box. | No |  |  |  |
| Click on a group to rename or delete it. | Instruction. | No |  |  |  |
| Add tag | Button. | No |  |  |  |
| enter a new tag | Grey hint in the name box. | No |  |  |  |
| search tags | Grey hint in the search box. | No |  |  |  |
| Hidden tags stay on players but are not shown. Select one and turn off Hide Everywhere to show it again. | Explains the Hidden tab. | No |  |  |  |
| Nothing is hidden. | The Hidden tab is empty. | No |  |  |  |
| No tags match your search. | Nothing found. | No |  |  |  |
| All Types | Filter: every kind of tag. | No |  |  |  |
| Zones | Filter: field operation zones. | No |  |  |  |
| Raids | Filter: field operation raids. | Yes | レイド | Raids | Raids |
| Critical Engagements | Filter. | Yes | クリティカルエンゲージメント | Les affrontements cruciaux | Kritische Gefechte |
| Notorious Monsters | Filter. The game's text is the singular. | Yes | ノートリアスモンスター | Monstre célèbre | Notorisches Monster |
| Your Tags | Heading. | No |  |  |  |
| Tags you made and add to players yourself. | Explains Your Tags. | No |  |  |  |
| Added when you see a player on a job or phantom job. | Explains job tags. | No |  |  |  |
| Added when you are in a duty with a player. | Explains duty tags. | No |  |  |  |
| Field op zones, field op raids, critical engagements and notorious monsters you have been in. | Explains field op tags. | No |  |  |  |
| Shown on a player's encounter when something happens, like leaving early. | Explains markers. | No |  |  |  |
| Given to players in PvP matches for their results, like most kills on their team. | Explains medals. | No |  |  |  |
| Select a tag to edit it. | Shown when no tag is selected. | No |  |  |  |
| The text shown on the tag. | Help for Name. | No |  |  |  |
| What the tag means. It shows when you hover the tag. | Help for Description. | No |  |  |  |
| What does this tag mean? | Grey hint in the empty description box. | No |  |  |  |
| The tag's background color. | Help for Color. | No |  |  |  |
| Hide Everywhere | Setting: don't show this tag on anyone. | No |  |  |  |
| Hidden tags stay on players but are not shown, unless a player is set to show it. | Help for Hide Everywhere. | No |  |  |  |
| A game icon or symbol shown before the tag. | Help for Icon. | No |  |  |  |
| A tag you made. Add it to players from their Tags tab. | Says what kind of tag this is. | No |  |  |  |
| A default tag. It is added when you see a player on this job. | Says what kind of tag this is. | No |  |  |  |
| A default tag. It is added when you are in this duty with a player. | Says what kind of tag this is. | No |  |  |  |
| A default tag. It is shown on field op events you were in, not added to players. | Says what kind of tag this is. | No |  |  |  |
| A default tag. It is added when you see a player on this phantom job in Occult Crescent, and shows paired with their job. | Says what kind of tag this is. | No |  |  |  |
| A default tag. It is shown on a player's encounter when this happens, not added to the player. | Says what kind of tag this is. | No |  |  |  |
| {0} players | How many players have the tag. | No |  |  |  |
| 1 player | One player has the tag. | No |  |  |  |
| Save the changes to this tag. | Help for Save. | No |  |  |  |
| Delete this tag and remove it from every player. | Help for Delete. | No |  |  |  |
| Reset to Default | Button. | No |  |  |  |
| Put the name, description, color and visibility back to the defaults. | Help for Reset to Default. | No |  |  |  |
| Delete the tag {0}? It will be removed from {1}. | {0} is the tag, {1} is "1 player" or "5 players". | No |  |  |  |
| No Icon | Choice: show no icon. | No |  |  |  |
| Icons (enable more on the Icons page) | Heading in the icon picker. | No |  |  |  |
| search icons | Grey hint in the search box. | No |  |  |  |
| Show Enabled | Only show icons you've turned on. | No |  |  |  |
| Hide icons that have not been enabled. | Help for Show Enabled. | No |  |  |  |

## Settings: what gets saved

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Never | Choice: save nobody. The game's Japanese for "Never" means "don't show", so it doesn't fit. | No |  |  |  |
| Instance | Choice: save everyone in your copy of the zone. | No |  |  |  |
| Which players to add in Eureka, Bozja and Occult Crescent. Never adds no one. Party adds only your party. Events adds your party and players at a tracked notorious monster or critical engagement. Instance adds everyone in the zone and at each event. | Help for Add Players in field operations. Never, Party, Events and Instance must match the choices' own translations. | No |  |  |  |
| Which players to add in PvP matches. Never adds no one. Party adds only your party. Team adds everyone on your team. Match adds everyone in the match, enemies included. | Help for Add Players in PvP. Never, Party, Team and Match must match the choices' own translations. | No |  |  |  |
| Automatically start tracking players found here. | Help for Add Players. | No |  |  |  |
| Record an encounter whenever you are in this kind of area with other players. | Help for Add Encounters. | No |  |  |  |
| Default Group | Setting: the group new players go into. | No |  |  |  |
| The group new players from this source are placed in. | Help for Default Group. | No |  |  |  |
| Default Groups | Setting: the groups new players go into. | No |  |  |  |
| The groups new players from this source are placed in. | Help for Default Groups. | No |  |  |  |
| The groups new players met in these duties are placed in. | Help for Default Groups on duties. | No |  |  |  |
| The groups new players met in PvP are placed in. | Help for Default Groups in PvP. | No |  |  |  |
| Would you like to remove all players added to these groups through this setting? | Asked when you take a group out of this setting. | No |  |  |  |
| Keep Grouping | Answer: leave those players in the groups. | No |  |  |  |
| Default Duty Settings | Heading: used by every duty unless changed. | No |  |  |  |
| Duties use the default duty settings. A duty type can have its own settings, and a single duty can have its own on top of that. The most specific one wins: a duty's own setting, then its duty type's, then the defaults. A setting that ends up matching what it would inherit goes back to the default. | Explains that the most specific setting wins. | No |  |  |  |
| Duty Type | Choose a kind of duty. | No |  |  |  |
| Specific Duty | Choose one duty. | No |  |  |  |
| Choose a duty type | Hint in the picker. | No |  |  |  |
| Choose a duty | Hint in the picker. | No |  |  |  |
| Duty Type Settings | Heading. | No |  |  |  |
| Specific Duty Settings | Heading. | No |  |  |  |
| Pick a duty type to give it its own settings. | Help for Duty Type. | No |  |  |  |
| Pick a duty to give it its own settings. | Help for Specific Duty. | No |  |  |  |
| Restore Default Settings | Button. | Yes | 設定を初期化 | Réinitialiser les réglages | Einstellungen zurücksetzen |
| Restore All Duty Settings to Default | Button. | No |  |  |  |
| Restore every duty setting on this page to its default? This includes Default Duty Settings, every duty type and every individual duty. | Question before doing it. | No |  |  |  |
| Restore Default Duty Settings, every duty type and every individual duty to their defaults. | Help for that button. | No |  |  |  |
| Show Duty Completions | Setting. | No |  |  |  |
| Show whether you completed duties of this kind. Duty completions are always recorded, so turning this on also shows past completions. High end duties always show completions. | Help for Show Duty Completions. | No |  |  |  |
| Show Deaths | Setting. | Close: "Times KO'd" | 戦闘不能数 | Morts | K. o. |
| Show how many times each player died in duties of this kind on the encounter page. Deaths are always counted, so turning this on also shows past deaths. | Help for Show Deaths. | No |  |  |  |
| Use Duty Completion Settings | Setting: do extra things when you complete a duty. | No |  |  |  |
| Do things when you complete duties of this kind: add everyone in the duty to groups and tags, give them a name color and icons, and choose how completed duties look. Unmarking a completion does not undo any of it. | Help for Use Duty Completion Settings. | No |  |  |  |
| Completion Groups | Setting. | No |  |  |  |
| Groups everyone in the duty is added to when you complete it. | Help for Completion Groups. | No |  |  |  |
| Completion Tags | Setting. | No |  |  |  |
| Tags everyone in the duty is given when you complete it. | Help for Completion Tags. | No |  |  |  |
| Completed Duty Color | Setting: color of the duty. | No |  |  |  |
| The color completed duties show in the encounter list and duty pages. This applies to past completions too. | Help for Completed Duty Color. | No |  |  |  |
| Completed Duty Icon | Setting: icon of the duty. | No |  |  |  |
| The icon shown next to completed duties. This applies to past completions too. Choose No Icon to hide it. | Help for Completed Duty Icon. | No |  |  |  |
| Completion Player Color | Setting: color given to the players. | No |  |  |  |
| The name color everyone in the duty is given once when you complete it. Changing this later does not change players who already have it. | Help for Completion Player Color. | No |  |  |  |
| Completion Player Icons | Setting: icons given to the players. | No |  |  |  |
| Icons everyone in the duty is given once in their list icon slots when you complete it. Changing this later does not change players who already have them. Slots left on No Icon are not changed. | Help for Completion Player Icons. | No |  |  |  |
| Track Critical Engagements | Setting. "Track" means save, not follow. | Close: "Critical Engagements" | クリティカルエンゲージメント | Les affrontements cruciaux | Kritische Gefechte |
| Record critical engagements in field operations, including Castrum Lacus Litore and the Dalriada. | Help for Track Critical Engagements. | No |  |  |  |
| Track Notorious Monsters | Setting. "Track" means save, not follow. | Close: "notorious monster" | ノートリアスモンスター | Monstre célèbre | Notorisches Monster |
| Record notorious monsters in Eureka. | Help for Track Notorious Monsters. | No |  |  |  |
| Default PvP Settings | Heading. | No |  |  |  |
| PvP matches use the default PvP settings. A mode can have its own settings on top of that, and its own setting wins. A setting that ends up matching the default goes back to it. | Explains that a mode's own setting wins. | No |  |  |  |
| Mode Settings | Heading: settings for one PvP mode. | No |  |  |  |
| PvP Mode | Choose Crystalline Conflict, Frontlines or Rival Wings. A kind of PvP, not a switch that turns PvP on. | No |  |  |  |
| Choose a mode | Hint in the picker. | No |  |  |  |
| Pick a mode to give it its own settings. | Help for PvP Mode. | No |  |  |  |
| Show K/D/A | Setting. | Close: "K/D/A" | K/D/A | P/M/S | S/K/U |
| Show each player's kills, deaths and assists on the match page, and their averages on their own page. | Help for Show K/D/A. | No |  |  |  |
| Show Match Result | Setting. | No |  |  |  |
| Show whether each match was a win or a loss, as a tag at the end of its row, and the winner, placings and team scores on the match page. | Help for Show Match Result. | No |  |  |  |
| Show Match Statistics | Setting. | No |  |  |  |
| Show the other statistics from the results screen on the match page, such as damage dealt, damage taken, HP restored and each map's own objective. | Help for Show Match Statistics. | No |  |  |  |
| Show the medals players earn in each match, such as Team MVP and Battle Medic, and the button that hides them on a match page. | Help for Show Medals. | No |  |  |  |
| Split Game Modes by Map | Setting. | No |  |  |  |
| Show each mode's maps on a player's duty page. Opening a map lists the matches played on it. When off, opening a mode lists all its matches. | Help for Split Game Modes by Map. | No |  |  |  |

## Settings: social lists

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Friend List | Your friend list. | Yes | フレンドリスト | Liste d'amis | Freunde |
| FL | Short for Friend List. Players also use FL for Frontline, so avoid confusion. | No |  |  |  |
| Blacklist | Your blacklist. | Yes | ブラックリスト | Liste noire | Schwarze Liste |
| BL | Short for Blacklist. | No |  |  |  |
| Linkshell | Linkshell. | Yes | リンクシェル | Linkshell | Kontaktkreis |
| LS | Short for Linkshell. | No |  |  |  |
| Cross-world Linkshell | Cross-world linkshell. | Yes | クロスワールドリンクシェル | Linkshell inter-Monde | Welten-Kontaktkreis |
| CWLS | Short for Cross-world Linkshell. | No |  |  |  |
| FL/BL/FC | Tab: friend list, blacklist and free company together. | No |  |  |  |
| Track players in this list | Setting: save everyone on the list. | No |  |  |  |
| Create a group from this list | Setting. | No |  |  |  |
| Creates a group that always holds exactly the players in this list. You can't add or remove its players by hand. Turning this off deletes the group. | Help for Create a group from this list. | No |  |  |  |
| Group: {0} | The group made from this list. | No |  |  |  |
| This will delete the group. Continue? | Question when turning it off. | No |  |  |  |
| Delete group | Button. | No |  |  |  |
| Sync with Dynamic Group | Setting: make a group from a list. "Dynamic" means it updates by itself. | No |  |  |  |
| Keep the players in this list in sync with a dynamic group. | Help for that setting. | No |  |  |  |
| Showing social list settings for | Goes before a character picker. | No |  |  |  |
| The character whose friend list, free company and linkshells you are looking at. Each of your characters has its own lists. | Help for the character picker. | No |  |  |  |
| Forget | Button: remove one of your characters from this page. | No |  |  |  |
| Forget this character and remove all the players from its lists | Help for Forget. | No |  |  |  |
| Forget this character and its lists? | Question before doing it. | No |  |  |  |
| Adds players from your friend list to Have We Met? every time you log in, and whenever you open your friend list. | Help for the friend list. | No |  |  |  |
| Adds players from your blacklist to Have We Met? every time you log in, and whenever you open your blacklist. | Help for the blacklist. | No |  |  |  |
| Adds your free company members to Have We Met? whenever you open the Free Company window. For a large company, open all three pages in the bottom right so everyone loads. | Help for the free company. | No |  |  |  |
| Adds the members of this linkshell to Have We Met? whenever you open the linkshell window. | Help for a linkshell. | No |  |  |  |
| Adds the members of this cross-world linkshell to Have We Met? whenever you open the cross-world linkshell window. | Help for a cross-world linkshell. | No |  |  |  |
| This will add players found on social lists to Have We Met. With this unchecked, only players already in your list will be updated. | Help for saving players from lists. | No |  |  |  |
| Assign a group of your choosing when a new player is added to a social list. The player won't be automatically removed if they leave the social list. | Help for the default group of a list. | No |  |  |  |
| No player characters found. | HWM hasn't seen any of your characters yet. | No |  |  |  |

## Settings: backups and deleting

| English | What it means | In FF14? | Japanese | French | German |
|---|---|---|---|---|---|
| Backups | Tab. | No |  |  |  |
| Run Backup | Button: make a backup now. | No |  |  |  |
| Cleanup Backups | Button: delete old backups. | No |  |  |  |
| Run Backup Before | Setting: make one before deleting records. | No |  |  |  |
| Make a backup before running a data action, so a mistake can be undone. | Help for Run Backup Before. | No |  |  |  |
| No backups found. | The list is empty. | No |  |  |  |
| Something went wrong. Restart your computer and try again. | A backup failed. | No |  |  |  |
| Automatic | Kind of backup: made by HWM. | Yes |  | Automatique | Automatisch |
| Manual | Kind of backup: made by you. Not an instruction book. | No |  |  |  |
| Upgrade | Kind of backup: made before a new HWM version. Not gear. | No |  |  |  |
| Delete Records | Tab. | No |  |  |  |
| Select what you want to delete | Choose players, settings or encounters. | No |  |  |  |
| Warning: This is the danger zone. These actions cannot be undone! | Warning above the delete tools. | No |  |  |  |
| You may want to create a backup before deleting. You can do that in the Backups tab. | Advice. | No |  |  |  |
| Only players in groups | Limit deleting to certain groups. | No |  |  |  |
| Any player | No limit. | No |  |  |  |
| Pick groups to delete only players in them. While groups are picked, "keep players with groups" is ignored. | Help. The quoted words must match that option's translation. | No |  |  |  |
| Pick groups to delete only the settings of players in them. While groups are picked, "keep settings for players with groups" is ignored. | Help. The quoted words must match that option's translation. | No |  |  |  |
| Select what kind of players you want to keep | Heading: these are NOT deleted. | No |  |  |  |
| Select which players' settings you want to keep | Heading: these are NOT deleted. | No |  |  |  |
| Select what kind of encounters you want to keep | Heading: these are NOT deleted. | No |  |  |  |
| Keep encounters from the last 90 days | Not deleted if ticked. | No |  |  |  |
| Keep encounters in high-end content | Not deleted if ticked. | Close: "High-end Duty" | 高難易度コンテンツ | Missions à difficulté élevée | Schwierige Inhalte |
| Keep encounters in normal content | Not deleted if ticked. | No |  |  |  |
| Keep encounters in the overworld | Not deleted if ticked. | No |  |  |  |
| Keep players seen in the last 90 days | Not deleted if ticked. | No |  |  |  |
| Keep players with any settings | Not deleted if ticked. | No |  |  |  |
| Keep players with groups | Not deleted if ticked. | No |  |  |  |
| Keep players with encounters | Not deleted if ticked. | No |  |  |  |
| Keep players with notes | Not deleted if ticked. | No |  |  |  |
| Keep settings for players seen in the last 90 days | Not deleted if ticked. | No |  |  |  |
| Keep settings for players with groups | Not deleted if ticked. | No |  |  |  |
| Keep settings for players with encounters | Not deleted if ticked. | No |  |  |  |
| Keep settings for players with notes | Not deleted if ticked. | No |  |  |  |
| You will delete {0:N0}/{1:N0} {2} | {0} of {1} records. {2} is one of the next three phrases. Keep {0:N0} and {1:N0} exactly as they are. | No |  |  |  |
| player records | Goes into the sentence above. | No |  |  |  |
| player setting records | Goes into the sentence above. | No |  |  |  |
| encounter records | Goes into the sentence above. | No |  |  |  |
| Deleting records now... | It's working. | No |  |  |  |
| Deleted records successfully. | It worked. | No |  |  |  |
| No records to delete. | Nothing matches. | No |  |  |  |
| Batch Delete | Button that opens the Delete Records page. | No |  |  |  |
| You can delete multiple {0} at once in Batch Delete. Click the button to go there. | Tip. {0} is the kind of thing, such as players. | No |  |  |  |
| SQL Executor | Tool for advanced users. Keep "SQL". | No |  |  |  |
| Only PRAGMA and SELECT statements are allowed. | Database words. Keep PRAGMA and SELECT. | No |  |  |  |

## Old text that isn't used

These 111 entries are left over in `Language.resx`. Nothing in the code uses them, so don't translate them.

`AdvancedMatchingExplanation`, `AdvancedMatchingExplanationContains`, `AdvancedMatchingExplanationEnd`, `AdvancedMatchingExplanationExact`, `AdvancedMatchingExplanationExclude`, `AdvancedMatchingExplanationStart`, `AdvancedMatchingTitle`, `Banned`, `Blocked`, `Cancelled`, `Categories`, `CategorySpecificSetting`, `Chat`, `ChatChannel`, `ConfirmUnsync`, `Content`, `Contribute`, `ContributionUsage`, `CrowdinProject`, `DefaultSetting`, `DiscordRoleInfo`, `DonationsAppreciated`, `ExamplesExplanation`, `ExamplesExplanation1`, `ExamplesExplanation2`, `ExamplesExplanation3`, `ExamplesTitle`, `Failed`, `ForDevelopersTitle`, `ForEveryoneTitle`, `ForTranslatorsTitle`, `Help`, `HelpWithTranslation`, `HighEndContent`, `History`, `HowToSearchExplanation`, `HowToSearchTitle`, `Inherit`, `Integrations`, `LargeFeatureDiscussion`, `LastUpdated`, `LastUpdatedNever`, `Level`, `LocalPlayers`, `Lodestone`, `LodestoneLocale`, `MergePlayers`, `MergePlayersDupe`, `MergePlayersInstructions`, `NoIconsEnabledMessage`, `NoPlayersFound`, `NoSpecialPerks`, `NotApplicable`, `NumberOfRecordsToBeDeleted`, `OpenForDevHelp`, `OpenLodestone`, `Override`, `PitchInIntro`, `Player`, `PlayerSummary`, `PreserveConfigState`, `PreserveMainWindowState`, `Purge`, `ReplaceGameTitleWithCategoryName`, `ReplaceGameTitleWithCustomTitle`, `ReportFindings`, `ResetCategoryTooltip`, `ResetLodestone`, `ResetPlayers`, `ReviewGitHub`, `RunAction`, `SearchOptionsExplanation`, `SearchOptionsExplanationDC`, `SearchOptionsExplanationDefault`, `SearchOptionsExplanationFC`, `SearchOptionsExplanationGender`, `SearchOptionsExplanationNotes`, `SearchOptionsExplanationRace`, `SearchOptionsExplanationTags`, `SearchOptionsExplanationWorld`, `SearchOptionsTitle`, `SearchPlayersInputHint`, `SelectPlayerToDelete`, `SelectPlayerToUpdate`, `ShowCategories`, `ShowHideHaveWeMetConfig`, `ShowOpenLodestone`, `ShowTags`, `SignUpTest`, `SocialListSyncCategoryHelpText`, `SocialListWarning`, `StableExperience`, `SupportFurtherTitle`, `SyncWithVisibility`, `UnassignCategoryTooltip`, `UnassignDynamicCategoryTooltip`, `Unavailable`, `Unverified`, `UseCustomChatChannel`, `Verified`, `Visibility`, `VisibilityType`, `Voidlist`, `Whitelist`, `AboutAuthor`, `AboutVersion`, `AboutDiscord`, `AboutDiscordThread`, `AboutIssues`, `AboutKoFi`, `About`
