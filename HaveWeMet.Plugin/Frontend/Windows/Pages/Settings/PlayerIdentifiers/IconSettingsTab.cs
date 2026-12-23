using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class IconSettingsTab : SettingsScreenBase
{
    #region Fields

    private int SelectedIconCategory;
    private string IconSearchInput = string.Empty;
    private bool OnlyShowEnabledIcons;

    #endregion

    #region Properties

    private List<FontAwesomeIcon> Icons { get; }
    private Dictionary<string, List<FontAwesomeIcon>> CategorizedIcons { get; }
    private string[] IconCategories { get; }
    private List<FontAwesomeIcon> EnabledIcons { get; }

    #endregion

    #region Constructors

    public IconSettingsTab()
    {
        this.IconCategories = FontAwesomeHelpers.GetCategories();
        this.Icons = FontAwesomeHelpers.GetIcons();
        this.Icons.Remove(FontAwesomeIcon.None);
        this.EnabledIcons = this.Config.Icons;

        var iconsByCategory = this.IconCategories.ToDictionary(c => c, _ => new List<FontAwesomeIcon>());
        foreach (var icon in this.Icons)
        {
            foreach (var category in icon.GetCategories())
            {
                iconsByCategory[category].Add(icon);
            }
        }

        this.CategorizedIcons = iconsByCategory;
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        Dropdown.Draw("###FontAwesomeCategorySearch", ref this.SelectedIconCategory, this.IconCategories, 160);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(180f * ImGuiHelpers.GlobalScale);
        GlassControls.SearchField("###FontAwesomeInputSearch", Language.SearchIconsHint, ref this.IconSearchInput, 50);
        ImGui.SameLine();
        SettingControls.ToggleRow(Language.OnlyShowEnabledIcons, ref this.OnlyShowEnabledIcons);

        var category = this.IconCategories[this.SelectedIconCategory];
        var visibleIcons = this.SelectedIconCategory == 0 ? this.Icons : this.CategorizedIcons[category];
        var filteredIcons = visibleIcons.Where(i => (!this.OnlyShowEnabledIcons || this.EnabledIcons.Contains(i)) && Enum.GetName(i)!.Contains(this.IconSearchInput, StringComparison.OrdinalIgnoreCase));
        ImGuiHelpers.ScaledDummy(2f);
        using var table = ImRaii.Table("IconTable", 3, ImGuiTableFlags.None);
        if (!table.Success)
        {
            return;
        }

        foreach (var icon in filteredIcons)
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
                if (!this.EnabledIcons.Remove(icon))
                {
                    this.EnabledIcons.Add(icon);
                }

                this.Config.Icons = this.EnabledIcons;
                ServiceContext.ConfigService.SaveConfig(this.Config);
                this.NotifyConfigChanged();
            }

            ImGui.TableNextColumn();
        }
    }

    #endregion
}
