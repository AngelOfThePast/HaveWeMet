using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class IconComponent : ConfigViewComponent
{
    #region Fields

    private readonly List<FontAwesomeIcon> Icons;
    private readonly Dictionary<string, List<FontAwesomeIcon>> CategorizedIcons;
    private readonly string[] IconCategories;
    private readonly List<FontAwesomeIcon> EnabledIcons;
    private int SelectedIconCategory;
    private string IconSearchInput = string.Empty;
    private bool OnlyShowEnabledIcons;

    #endregion

    #region Constructors

    public IconComponent()
    {
        this.IconCategories = FontAwesomeHelpers.GetCategories();
        this.Icons = FontAwesomeHelpers.GetIcons();
        this.Icons.Remove(FontAwesomeIcon.None);
        this.EnabledIcons = this.Config.Icons;
        this.CategorizedIcons = SetupCategorizedIcons(this.Icons, this.IconCategories);
    }

    #endregion

    #region Methods

    public override void Draw()
    {
        this.DrawIconSelectionControls();
        this.DrawIconsTable();
    }

    private static Dictionary<string, List<FontAwesomeIcon>> SetupCategorizedIcons(List<FontAwesomeIcon> icons_to_categorize, IEnumerable<string> categories)
    {
        var iconsDict = categories.ToDictionary(c => c, _ => new List<FontAwesomeIcon>());

        foreach (var icon in icons_to_categorize)
        {
            foreach (var category in icon.GetCategories())
            {
                iconsDict[category].Add(icon);
            }
        }

        return iconsDict;
    }

    private void DrawIconSelectionControls()
    {
        Helper.Combo("###FontAwesomeCategorySearch", ref this.SelectedIconCategory, this.IconCategories, 160);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(180f * ImGuiHelpers.GlobalScale);
        Helper.GlassSearch("###FontAwesomeInputSearch", Language.SearchIconsHint, ref this.IconSearchInput, 50);
        ImGui.SameLine();
        Helper.Checkbox(Language.OnlyShowEnabledIcons, ref this.OnlyShowEnabledIcons);
    }

    private void DrawIconsTable()
    {
        var filteredIcons = this.FilterIcons();
        ImGuiHelpers.ScaledDummy(2f);

        using var table = ImRaii.Table("IconTable", 3, ImGuiTableFlags.None);
        if (!table.Success)
        {
            return;
        }

        foreach (var icon in filteredIcons)
        {
            this.DrawIconCell(icon);
            ImGui.TableNextColumn();
        }
    }

    private IEnumerable<FontAwesomeIcon> FilterIcons()
    {
        var category = this.IconCategories[this.SelectedIconCategory];
        var visibleIcons = this.SelectedIconCategory == 0 ? this.Icons : this.CategorizedIcons[category];
        return visibleIcons.Where(i =>
            (!this.OnlyShowEnabledIcons ||
             this.EnabledIcons.Contains(i)) &&
            (string.IsNullOrEmpty(this.IconSearchInput) ||
             Enum.GetName(i)!.Contains(this.IconSearchInput, StringComparison.OrdinalIgnoreCase)));
    }

    private void DrawIconCell(FontAwesomeIcon icon)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.HealerGreen, this.EnabledIcons.Contains(icon)))
        using (ImRaii.Group())
        {
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                ImGui.TextUnformatted(icon.ToIconString());
            }

            ImGui.SameLine();

            ImGui.TextUnformatted(Enum.GetName(icon)!);
        }

        if (ImGui.IsItemClicked())
        {
            this.ToggleIcon(icon);
        }
    }

    private void ToggleIcon(FontAwesomeIcon icon)
    {
        if (!this.EnabledIcons.Remove(icon))
        {
            this.EnabledIcons.Add(icon);
        }

        this.Config.Icons = this.EnabledIcons;
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.NotifyConfigChanged();
    }

    #endregion
}
