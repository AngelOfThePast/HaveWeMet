using System.Numerics;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;
using HaveWeMet.Handler;

namespace HaveWeMet.Windows;

public static class PartyFinderButton
{
    private const string ListingWindowName = "LookingForGroupDetail";
    private const string ButtonWindowId = "###HaveWeMetPartyFinderButton";
    private const string ButtonLabel = "Have we met?";
    private const float BottomClearance = 56f;
    private const float BackButtonCenterAcrossWindow = 0.80f;

    private const ImGuiWindowFlags WindowFlags =
        ImGuiWindowFlags.NoDecoration |
        ImGuiWindowFlags.NoMove |
        ImGuiWindowFlags.NoBackground |
        ImGuiWindowFlags.NoSavedSettings |
        ImGuiWindowFlags.NoFocusOnAppearing |
        ImGuiWindowFlags.AlwaysAutoResize;

    public static unsafe void Draw()
    {
        if (!ServiceContext.ConfigService.GetConfig().ShowPartyFinderButton)
            return;

        if (!Plugin.PartyFinderWatcher.IsViewingListing)
            return;

        var listingWindow = Plugin.GameGui.GetAddonByName<AtkUnitBase>(ListingWindowName);
        if (listingWindow == null || !listingWindow->IsVisible)
            return;

        var scale = listingWindow->Scale;
        var aboveBackButton = new Vector2(
            listingWindow->X + (listingWindow->GetScaledWidth(true) * BackButtonCenterAcrossWindow),
            listingWindow->Y + listingWindow->GetScaledHeight(true) - (BottomClearance * scale));

        ImGui.SetNextWindowPos(aboveBackButton, ImGuiCond.Always, new Vector2(0.5f, 1));
        // TODO: match the width and font of the game's own Back button.
        if (ImGui.Begin(ButtonWindowId, WindowFlags) && ImGui.Button(ButtonLabel))
            GuiController.ShowPartyFinderPlayers();

        ImGui.End();
    }
}
