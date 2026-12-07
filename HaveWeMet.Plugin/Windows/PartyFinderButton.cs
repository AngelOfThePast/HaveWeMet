using System;
using System.Numerics;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;
using HaveWeMet.Handler;
using KamiToolKit.Core.Enums;
using KamiToolKit.Services.Controllers;
using KamiToolKit.UI.Nodes.Components;

namespace HaveWeMet.Windows;

public sealed unsafe class PartyFinderButton : IDisposable
{
    private const string ListingWindowName = "LookingForGroupDetail";
    private const string ButtonLabel = "Have we met?";
    private const string ButtonTooltip = "Show the players in this listing that you've met.";
    private const uint ButtonNodeId = 100_000;
    private const float HeightAboveJoinPartyButton = 244f;
    private const int FirstComponentNodeType = 1000;

    private readonly AddonController<AtkUnitBase> listingWindow;
    private TextButtonNode? button;

    public PartyFinderButton()
    {
        listingWindow = new AddonController<AtkUnitBase>
        {
            AddonName = ListingWindowName,
            OnUpdate = ShowOrAttach,
            OnFinalize = _ => DetachButton(),
        };
    }

    public Task EnableAsync() => listingWindow.EnableAsync();

    private void ShowOrAttach(AtkUnitBase* window)
    {
        if (button == null)
            AttachButton(window);

        if (button != null)
            button.IsVisible = ServiceContext.ConfigService.GetConfig().ShowPartyFinderButton;
    }

    private void AttachButton(AtkUnitBase* window)
    {
        var joinParty = FindJoinPartyButton(window);
        if (joinParty == null)
            return;

        var joinPartyNode = (AtkResNode*)joinParty;
        button = new TextButtonNode
        {
            NodeId = ButtonNodeId,
            String = ButtonLabel,
            TextTooltip = ButtonTooltip,
            Size = new Vector2(joinPartyNode->Width, joinPartyNode->Height),
            Position = new Vector2(joinPartyNode->X, joinPartyNode->Y - HeightAboveJoinPartyButton),
        };
        button.OnClick = GuiController.ShowPartyFinderPlayers;
        button.AttachNode(joinParty, NodePosition.AfterTarget);
    }

    private void DetachButton()
    {
        button?.Dispose();
        button = null;
    }

    private static AtkComponentNode* FindJoinPartyButton(AtkUnitBase* window)
    {
        AtkResNode* joinParty = null;
        for (var i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var node = window->UldManager.NodeList[i];
            if (IsVisibleButton(node) && (joinParty == null || IsFurtherDownLeft(node, joinParty)))
                joinParty = node;
        }

        return (AtkComponentNode*)joinParty;
    }

    private static bool IsVisibleButton(AtkResNode* node) =>
        node != null && node->IsVisible() && (int)node->Type >= FirstComponentNodeType &&
        ((AtkComponentNode*)node)->GetAsAtkComponentButton() != null;

    private static bool IsFurtherDownLeft(AtkResNode* node, AtkResNode* current) =>
        node->ScreenY > current->ScreenY || (node->ScreenY == current->ScreenY && node->ScreenX < current->ScreenX);

    public void Dispose()
    {
        listingWindow.Dispose();
        DetachButton();
    }
}
