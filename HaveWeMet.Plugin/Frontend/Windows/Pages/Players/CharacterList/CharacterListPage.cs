using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class CharacterListPage : PlayerListPageBase
{
    #region Fields

    private const int DeleteDelaySeconds = 5;
    private const long ReloadIntervalMs = 30000;

    #endregion

    #region Properties

    private ScrollingList<Player> CharacterRows { get; }
    private List<Player> SortedCharacters { get; set; } = [];
    private Dictionary<int, string> CharacterNames { get; set; } = [];
    private long LoadedAt { get; set; }

    public override MainListMode Mode => MainListMode.Characters;

    #endregion

    #region Constructors

    public CharacterListPage(IMainPresenter presenter) : base(presenter, "##CharacterListDeletePrompt")
    {
        this.CharacterRows = new ScrollingList<Player>("###CharacterList", new ScrollingListRow<Player>(c => $"{c.Id}", this.IsOpen, RowHeight, this.DrawCharacter, this.ToggleOpen, this.DrawCharacterMenu));
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        this.CharacterRows.Draw(this.YourCharactersByEncounters());
    }

    private void DrawCharacter(Player character)
    {
        using var group = ImRaii.Group();
        using var font = Plugin.Fonts.PlayerList.Push();
        PlayerNameText.Draw(character, display_name: this.CharacterNames.GetValueOrDefault(character.Id));
    }

    private void DrawCharacterMenu(Player character)
    {
        this.DrawOpenOrClose(character);
        if (GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
        {
            this.DeletePrompt.AskToDelete(string.Format(Language.DeleteCharacterQuestion, character.Name), () => this.AskToReallyDelete(character), DeleteDelaySeconds);
        }
    }

    #endregion

    #region Actions

    public override void Invalidate() => this.LoadedAt = 0;

    private void AskToReallyDelete(Player character)
    {
        this.DeletePrompt.AskToDelete(string.Format(Language.ReallyDeleteCharacterQuestion, character.Name), () => this.DeleteCharacter(character), DeleteDelaySeconds);
    }

    private void DeleteCharacter(Player character)
    {
        this.CloseIfOpen(character);
        LocalPlayerService.DeleteYourCharacter(character);
        this.Invalidate();
    }

    #endregion

    #region Loading

    private List<Player> YourCharactersByEncounters()
    {
        if (this.LoadedAt != 0 && Environment.TickCount64 - this.LoadedAt < ReloadIntervalMs)
        {
            return this.SortedCharacters;
        }

        var encounterCounts = EncounterService.GetDutyCountsByCharacter();
        this.SortedCharacters = ServiceContext.PlayerCacheService.GetYourCharacters()
                                                                 .OrderByDescending(c => encounterCounts.GetValueOrDefault(c.ContentId))
                                                                 .ToList();
        this.CharacterNames = this.SortedCharacters.ToDictionary(c => c.Id, CharacterName);
        this.LoadedAt = Environment.TickCount64;
        return this.SortedCharacters;
    }

    private static string CharacterName(Player character)
    {
        var displayName = LocalPlayerService.CharacterDisplayName(character.ContentId);
        return displayName.Length > 0 ? displayName : character.Name;
    }

    #endregion
}
