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
    #region Fields

    private const string ListingWindowName = "LookingForGroupDetail";
    private const string ButtonLabel = "Have we met?";
    private const string ButtonTooltip = "Show the players in this listing that you've met.";
    private const uint ButtonNodeId = 100_000;
    private const float HeightAboveJoinPartyButton = 244f;
    private const int FirstComponentNodeType = 1000;
    private const float AllianceLabelHeight = 14f;
    private readonly AddonController<AtkUnitBase> listingWindow;
    private TextButtonNode? button;
    private float placedRowsShift = -1f;

    #endregion

    #region Constructors

    public PartyFinderButton()
    {
        listingWindow = new AddonController<AtkUnitBase>
        {
            AddonName = ListingWindowName,
            OnUpdate = ShowOrAttach,
            OnFinalize = _ => DetachButton(),
        };
    }

    #endregion

    #region Methods

    public Task EnableAsync() => listingWindow.EnableAsync();

    private void ShowOrAttach(AtkUnitBase* window)
    {
        if (button == null)
        {
            AttachButton(window);
        }

        if (button == null)
        {
            return;
        }

        button.IsVisible = ServiceContext.ConfigService.GetConfig().ShowPartyFinderButton;
        PlaceButton(window);
    }

    private void PlaceButton(AtkUnitBase* window)
    {
        var joinParty = (AtkResNode*)FindJoinPartyButton(window);
        if (joinParty == null || button == null)
        {
            return;
        }

        var rowsShift = PartyRowsShift(window, joinParty);
        button.Position = new Vector2(joinParty->X, joinParty->Y - HeightAboveJoinPartyButton - rowsShift);
        if (rowsShift == placedRowsShift)
        {
            return;
        }

        placedRowsShift = rowsShift;
        Plugin.PluginLog.Information($"[PartyFinder] Placed the Have we met? button {rowsShift} higher for the listing's extra party rows.");
    }

    private static float PartyRowsShift(AtkUnitBase* window, AtkResNode* bottomButton)
    {
        var top = float.MaxValue;
        var bottom = float.MinValue;
        for (var i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var node = window->UldManager.NodeList[i];
            if (!IsPartyRowButton(node, bottomButton))
            {
                continue;
            }

            top = Math.Min(top, node->ScreenY);
            bottom = Math.Max(bottom, node->ScreenY);
        }

        return top >= bottom ? 0f : ((bottom - top) / window->Scale) + AllianceLabelHeight;
    }

    private static bool IsPartyRowButton(AtkResNode* node, AtkResNode* bottomButton) =>
        node != null && node->NodeId != ButtonNodeId && IsVisibleButton(node) && node->Width == bottomButton->Width && node->Height == bottomButton->Height && node->ScreenY < bottomButton->ScreenY - 1f;

    private void AttachButton(AtkUnitBase* window)
    {
        var joinParty = FindJoinPartyButton(window);
        if (joinParty == null)
        {
            return;
        }

        var joinPartyNode = (AtkResNode*)joinParty;
        button = new TextButtonNode
        {
            NodeId = ButtonNodeId,
            String = ButtonLabel,
            TextTooltip = ButtonTooltip,
            Size = new Vector2(joinPartyNode->Width, joinPartyNode->Height),
        };
        button.OnClick = GuiController.ShowPartyFinderPlayers;
        button.AttachNode(joinParty, NodePosition.AfterTarget);
    }

    private void DetachButton()
    {
        button?.Dispose();
        button = null;
        placedRowsShift = -1f;
    }

    private static AtkComponentNode* FindJoinPartyButton(AtkUnitBase* window)
    {
        AtkResNode* joinParty = null;
        for (var i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var node = window->UldManager.NodeList[i];
            if (IsVisibleButton(node) && node->NodeId != ButtonNodeId && (joinParty == null || IsFurtherDownLeft(node, joinParty)))
            {
                joinParty = node;
            }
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

    #endregion
}
