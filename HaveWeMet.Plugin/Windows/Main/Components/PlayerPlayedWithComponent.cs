using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerPlayedWithComponent
{
    private const string ShowTopLabel = "Show top";
    private const string ShowTopHelp = "How many of the players you've run the most duties with on this character to list.";
    private const string NoPlayersText = "No players yet";
    private const float EncountersOffset = 260f;
    private const float NameOffset = 2f;
    private const int ShowTopComboWidth = 80;

    private static readonly int[] TopCounts = [5, 10, 25, 50];
    private static readonly string[] TopCountNames = TopCounts.Select(count => count.ToString()).ToArray();

    private readonly IMainPresenter Presenter;

    public PlayerPlayedWithComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    public void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
        if (player == null)
            return;

        ImGuiHelpers.ScaledDummy(3f);
        var topCount = DrawShowTopRow();
        PanelText.SectionBreak();
        DrawPlayers(player, topCount);
    }

    private static int DrawShowTopRow()
    {
        var config = ServiceContext.ConfigService.GetConfig();
        var index = Math.Max(Array.IndexOf(TopCounts, config.CharacterTopPlayersCount), 0);
        using (Helper.BeginSettingRow(ShowTopLabel, "###PlayedWithShowTopRow", ShowTopHelp))
        {
            if (Helper.Combo("PlayedWithShowTop", ref index, TopCountNames, ShowTopComboWidth, false, false))
            {
                config.CharacterTopPlayersCount = TopCounts[index];
                ServiceContext.ConfigService.SaveConfig(config);
            }
        }

        return TopCounts[index];
    }

    private void DrawPlayers(PlayerView player, int topCount)
    {
        if (player.PlayedWith.Count == 0)
        {
            ImGui.TextDisabled(NoPlayersText);
            return;
        }

        var shown = player.PlayedWith.Take(topCount).ToList();
        PanelText.Heading(PanelLabels.Players(shown.Count));
        ImGuiHelpers.ScaledRelativeSameLine(EncountersOffset);
        PanelText.Heading(PanelLabels.Encounters);

        for (var index = 0; index < shown.Count; index++)
            DrawPlayer(index, shown[index].PlayerId, shown[index].Encounters);
    }

    private void DrawPlayer(int index, int playerId, int encounters)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerId);
        if (ImGui.Selectable($"###PlayedWith_{index}", false, ImGuiSelectableFlags.None, new Vector2(0, DefaultTagLabel.RowHeight)) && player != null)
            Presenter.OpenPlayerInList(player, PlayerListFilter.AllPlayers);

        ImGuiHelpers.ScaledRelativeSameLine(EncountersOffset);
        DefaultTagLabel.TextCenteredUnder(PanelLabels.Encounters, encounters.ToString());

        if (player == null)
            PlayerNameText.DrawUnknownInPillRow($"Player {playerId}", NameOffset);
        else
            PlayerNameText.DrawInPillRow(player, NameOffset);
    }
}
