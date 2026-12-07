using System;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerSummaryComponent : ViewComponent
{
    private const float SectionSpace = 2.8f;

    private readonly IMainPresenter Presenter;
    private float[] CurrentOffsets = [];
    private bool IsLanguageChanged = true;

    public PlayerSummaryComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
        Plugin.PluginInterface.LanguageChanged += _ => IsLanguageChanged = true;
    }

    public void CalcSize()
    {
        var offsets = new float[3];
        const string maxLengthName = "WWWWW";

        var maxNameWidth = Math.Max(ImGui.CalcTextSize(Language.Name).X, ImGui.CalcTextSize(maxLengthName).X);
        var maxHomeWorldWidth = Math.Max(ImGui.CalcTextSize(Language.Homeworld).X, ImGui.CalcTextSize(maxLengthName).X);
        var maxFreeCompanyWidth = Math.Max(ImGui.CalcTextSize(Language.FreeCompany).X, ImGui.CalcTextSize(maxLengthName).X);
        var maxAppearanceWidth = Math.Max(ImGui.CalcTextSize(Language.Appearance).X, ImGui.CalcTextSize(maxLengthName).X);

        var maxLastSeenWidth = Math.Max(ImGui.CalcTextSize(Language.LastSeen).X, ImGui.CalcTextSize(maxLengthName).X);
        var maxSeenCountWidth = Math.Max(ImGui.CalcTextSize(Language.SeenCount).X, ImGui.CalcTextSize(maxLengthName).X);
        var maxLastLocationWidth = Math.Max(ImGui.CalcTextSize(Language.LastLocation).X, ImGui.CalcTextSize(maxLengthName).X);

        var maxFirstSeenWidth = Math.Max(ImGui.CalcTextSize(Language.FirstSeen).X, ImGui.CalcTextSize(maxLengthName).X);

        var maxOffset0Width = Math.Max(maxNameWidth, Math.Max(maxHomeWorldWidth, Math.Max(maxFreeCompanyWidth, maxAppearanceWidth)));
        var maxOffset1Width = Math.Max(maxLastSeenWidth, Math.Max(maxSeenCountWidth, maxLastLocationWidth));
        var maxOffset2Width = maxFirstSeenWidth;

        offsets[0] = maxOffset0Width + (30f * ImGuiHelpers.GlobalScale);
        offsets[1] = offsets[0] + maxOffset1Width + (60f * ImGuiHelpers.GlobalScale);
        offsets[2] = offsets[1] + maxOffset2Width + (60f * ImGuiHelpers.GlobalScale);

        CurrentOffsets = offsets;
    }

    public override void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
        if (player == null)
            return;

        if (IsLanguageChanged)
        {
            CalcSize();
            IsLanguageChanged = false;
        }

        using var child = ImRaii.Child("###PlayerSummaryPlayer", new Vector2(-1, 0), false);
        if (!child.Success)
            return;

        if (player.IsYourCharacter)
        {
            DrawCharacterSummary(player);
            return;
        }

        DrawInfoStatHeadings();
        DrawName(player);
        DrawFirstSeen(player);
        DrawHomeworld(player);
        DrawLastSeen(player);
        DrawFreeCompany(player);
        DrawLastLocation(player);
        DrawAppearance(player);
        DrawSeenCount(player);
        DrawClassBreakdown(player);
    }

    private void DrawCharacterSummary(PlayerView player)
    {
        PanelText.Heading(Language.PlayerInfo);
        DrawInfoRow(Language.Name, player.Name);
        DrawInfoRow(Language.Homeworld, player.HomeWorld);
        DrawInfoRow(Language.FreeCompany, player.FreeCompany);
        DrawClassBreakdown(player);
    }

    private void DrawInfoRow(string label, string value)
    {
        ImGui.TextUnformatted(label);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[0]);
        ImGui.TextUnformatted(value);
    }

    private void DrawAppearance(PlayerView player)
    {
        ImGui.TextUnformatted(Language.Appearance);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[0]);
        ImGui.TextUnformatted(player.Appearance);
    }

    private void DrawSeenCount(PlayerView player)
    {
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[1]);
        ImGui.TextUnformatted(Language.SeenCount);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[2]);
        ImGui.TextUnformatted(player.SeenCount);
    }

    private void DrawLastLocation(PlayerView player)
    {
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[1]);
        ImGui.TextUnformatted(Language.LastLocation);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[2]);
        ImGui.TextUnformatted(player.LastLocation);
    }

    private void DrawFreeCompany(PlayerView player)
    {
        ImGui.TextUnformatted(Language.FreeCompany);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[0]);
        ImGui.TextUnformatted(player.FreeCompany);
    }

    private void DrawLastSeen(PlayerView player)
    {
        ImGui.TextUnformatted(Language.LastSeen);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[2]);
        ImGui.TextUnformatted(player.LastSeen);
    }

    private void DrawHomeworld(PlayerView player)
    {
        ImGui.TextUnformatted(Language.Homeworld);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[0]);
        ImGui.TextUnformatted(player.HomeWorld);
        if (!string.IsNullOrEmpty(player.PreviousWorlds))
            Gw.Tooltip(string.Format(Language.PreviouslyOn, player.PreviousWorlds));

        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[1]);
    }

    private void DrawFirstSeen(PlayerView player)
    {
        ImGui.TextUnformatted(Language.FirstSeen);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[2]);
        ImGui.TextUnformatted(player.FirstSeen);
    }

    private void DrawName(PlayerView player)
    {
        ImGui.TextUnformatted(Language.Name);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[0]);
        ImGui.TextUnformatted(player.Name);
        if (!string.IsNullOrEmpty(player.PreviousNames))
            Gw.Tooltip(string.Format(Language.PreviouslyKnownAs, player.PreviousNames));

        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[1]);
    }

    private static void DrawClassBreakdown(PlayerView player)
    {
        ClassBreakdown.Draw(player.Encounters
            .Where(encounter => !DutyCategories.IsFieldOpVisit(encounter.TerritoryTypeId))
            .Concat(player.FieldOpRaids)
            .SelectMany(encounter => encounter.AllJobIds));
    }

    private void DrawInfoStatHeadings()
    {
        PanelText.Heading(Language.PlayerInfo);
        ImGuiHelpers.ScaledRelativeSameLine(CurrentOffsets[1]);
        PanelText.Heading(Language.PlayerStats);
    }

}
