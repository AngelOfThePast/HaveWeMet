using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly struct SettingRow : IDisposable
{
    #region Properties

    private string Title { get; }
    private Vector2 RowMin { get; }
    private float RowWidth { get; }
    private string? Help { get; }

    #endregion

    #region Constructors

    private SettingRow(string title, Vector2 row_min, float row_width, string? help)
    {
        this.Title = title;
        this.RowMin = row_min;
        this.RowWidth = row_width;
        this.Help = help;
    }

    #endregion

    #region Drawing

    public static SettingRow Begin(string title, string control_id, string? help = null)
    {
        var settingRow = new SettingRow(title, ImGui.GetCursorScreenPos(), ImGui.GetContentRegionAvail().X, help);
        Gw.BeginRow(title, default, control_id);
        ImGui.BeginGroup();
        return settingRow;
    }

    public void Dispose()
    {
        ImGui.EndGroup();
        Gw.EndRow();
        ShowHelp(this.Title, this.RowMin, this.RowWidth, this.Help);
    }

    public static void ShowHelp(string title, Vector2 row_min, float row_width, string? own_help = null)
    {
        var help = own_help ?? SettingHelp.For(title);
        if (help != null)
        {
            var rowMax = new Vector2(row_min.X + row_width, ImGui.GetCursorScreenPos().Y);
            Gw.TooltipFor(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(row_min, rowMax), help);
        }
    }

    #endregion
}
