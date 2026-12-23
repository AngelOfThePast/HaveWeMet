using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class PartySettingsTab
{
    #region Fields

    private const string PartyColorKey = "EncounterPartyColor";
    private const int PartySlotComboWidth = 80;
    private int PartySlotIndex;

    #endregion

    #region Properties

    private EncounterPlayers Players { get; }
    private TagIconPicker PartyIconPicker { get; } = new("##PartyIconPicker");
    private uint PartyColorId { get; set; }
    private ListIconSlot[] PartySlots { get; set; } = [];
    private HashSet<int> PartyGroupIds { get; } = [];
    private HashSet<int> PartyTagIds { get; } = [];

    #endregion

    #region Constructors

    public PartySettingsTab(EncounterPlayers players)
    {
        this.Players = players;
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        using var section = SettingsSection.Begin(Language.UpdatePartyDisplay);
        this.DrawColorRow();
        this.DrawIconRow();

        var groupOptions = ServiceContext.GroupService.GetGroups(false)
                                                      .Select(g => new DropdownOption(g.Id, g.Name))
                                                      .ToList();
        var tagOptions = PlayerAssignMenus.CustomTags()
                                          .Select(t => new DropdownOption(t.Id, t.Name, new TagIconChoice(t.IconType, t.IconId)))
                                          .ToList();
        Dropdown.DrawCheckRow(Language.Groups, groupOptions, this.PartyGroupIds, Language.PartyGroupsHelp);
        Dropdown.DrawCheckRow(Language.Tags, tagOptions, this.PartyTagIds, Language.PartyTagsHelp);
        using (ImRaii.Disabled(this.PartyGroupIds.Count == 0 && this.PartyTagIds.Count == 0))
        {
            if (GlassControls.Button(Language.Save))
            {
                PlayerBatchChanges.Assign(this.Players.PlayerIds, this.PartyGroupIds.ToList(), this.PartyTagIds.ToList(), GroupSource.Manual);
                this.ClearPicks();
            }
        }
    }

    private void DrawColorRow()
    {
        using var rowScope = SettingRow.Begin(Language.Color, "###PartyColorRow");
        var color = Sheets.GetUiColorAsVector4(this.PartyColorId);
        if (ColorPicker.DrawButton(PartyColorKey, ref color))
        {
            this.PartyColorId = Sheets.FindClosestTextColor(color).Id;
            PlayerBatchChanges.SetNameColor(this.Players.PlayerIds, this.PartyColorId);
            this.Players.Reload();
        }
    }

    private void DrawIconRow()
    {
        using var rowScope = SettingRow.Begin(Language.Icon, "###PartyIconRow");
        Dropdown.Draw("###PartyIconSlot", ref this.PartySlotIndex, ListIconStrip.SlotNames, PartySlotComboWidth);
        ImGui.SameLine();
        if (TagIconPicker.DrawButton("##PartyIconButton", this.CustomIcon()))
        {
            this.PartyIconPicker.Open();
        }

        var pickedIcon = this.PartyIconPicker.Draw();
        if (pickedIcon != null)
        {
            var iconSlot = new ListIconSlot(ListIconSource.Custom, pickedIcon.Value);
            if (this.PartySlotIndex < this.PartySlots.Length)
            {
                this.PartySlots[this.PartySlotIndex] = iconSlot;
            }

            PlayerBatchChanges.SetListIcon(this.Players.PlayerIds, this.PartySlotIndex, iconSlot);
            this.Players.Reload();
        }
    }

    #endregion

    #region Loading

    public void Load()
    {
        this.ClearPicks();
        var firstPlayer = this.Players.Participants.Select(p => p.Player)
                                                   .FirstOrDefault(p => p != null);
        if (firstPlayer != null)
        {
            this.PartyColorId = PlayerConfigService.GetNameColor(firstPlayer);
            this.PartySlots = PlayerConfigService.GetListIcons(firstPlayer);
        }
    }

    private void ClearPicks()
    {
        this.PartyGroupIds.Clear();
        this.PartyTagIds.Clear();
    }

    private TagIconChoice CustomIcon()
    {
        var iconSlot = this.PartySlots.ElementAtOrDefault(this.PartySlotIndex);
        return iconSlot.Source == ListIconSource.Custom ? iconSlot.CustomIcon : default;
    }

    #endregion
}
