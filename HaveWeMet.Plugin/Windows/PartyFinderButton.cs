using System;
using System.Numerics;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Services.Controllers;
using KamiToolKit.UI.Nodes.Components;

namespace HaveWeMet;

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
    private readonly AddonController<AtkUnitBase> ListingWindow;
    private TextButtonNode? Button;
    private float PlacedRowsShift = -1f;

    #endregion

    #region Constructors

    public PartyFinderButton()
    {
        this.ListingWindow = new AddonController<AtkUnitBase>
        {
            AddonName = ListingWindowName,
            OnUpdate = this.ShowOrAttach,
            OnFinalize = _ => this.DetachButton(),
        };
    }

    #endregion

    #region Methods

    public Task EnableAsync() => this.ListingWindow.EnableAsync();

    private void ShowOrAttach(AtkUnitBase* window)
    {
        if (this.Button == null)
        {
            this.AttachButton(window);
        }

        if (this.Button == null)
        {
            return;
        }

        this.Button.IsVisible = ServiceContext.ConfigService.GetConfig().ShowPartyFinderButton;
        this.PlaceButton(window);
    }

    private void PlaceButton(AtkUnitBase* window)
    {
        var joinParty = (AtkResNode*)FindJoinPartyButton(window);
        if (joinParty == null ||
            this.Button == null)
        {
            return;
        }

        var rowsShift = PartyRowsShift(window, joinParty);
        this.Button.Position = new Vector2(joinParty->X, joinParty->Y - HeightAboveJoinPartyButton - rowsShift);
        if (rowsShift == this.PlacedRowsShift)
        {
            return;
        }

        this.PlacedRowsShift = rowsShift;
        Plugin.PluginLog.Information($"[PartyFinder] Placed the Have we met? button {rowsShift} higher for the listing's extra party rows.");
    }

    private static float PartyRowsShift(AtkUnitBase* window, AtkResNode* bottom_button)
    {
        var top = float.MaxValue;
        var bottom = float.MinValue;
        for (var i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var node = window->UldManager.NodeList[i];
            if (!IsPartyRowButton(node, bottom_button))
            {
                continue;
            }

            top = Math.Min(top, node->ScreenY);
            bottom = Math.Max(bottom, node->ScreenY);
        }

        return top >= bottom ? 0f : ((bottom - top) / window->Scale) + AllianceLabelHeight;
    }

    private static bool IsPartyRowButton(AtkResNode* node, AtkResNode* bottom_button)
    {
        return node != null &&
               node->NodeId != ButtonNodeId &&
               IsVisibleButton(node) &&
               node->Width == bottom_button->Width &&
               node->Height == bottom_button->Height &&
               node->ScreenY < bottom_button->ScreenY - 1f;
    }

    private void AttachButton(AtkUnitBase* window)
    {
        var joinParty = FindJoinPartyButton(window);
        if (joinParty == null)
        {
            return;
        }

        var joinPartyNode = (AtkResNode*)joinParty;
        this.Button = new TextButtonNode
        {
            NodeId = ButtonNodeId,
            String = ButtonLabel,
            TextTooltip = ButtonTooltip,
            Size = new Vector2(joinPartyNode->Width, joinPartyNode->Height),
        };
        this.Button.OnClick = GuiController.ShowPartyFinderPlayers;
        this.Button.AttachNode(joinParty, NodePosition.AfterTarget);
    }

    private void DetachButton()
    {
        this.Button?.Dispose();
        this.Button = null;
        this.PlacedRowsShift = -1f;
    }

    private static AtkComponentNode* FindJoinPartyButton(AtkUnitBase* window)
    {
        AtkResNode* joinParty = null;
        for (var i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var node = window->UldManager.NodeList[i];
            if (IsVisibleButton(node) &&
                node->NodeId != ButtonNodeId &&
                (joinParty == null ||
                 IsFurtherDownLeft(node, joinParty)))
            {
                joinParty = node;
            }
        }

        return (AtkComponentNode*)joinParty;
    }

    private static bool IsVisibleButton(AtkResNode* node)
    {
        return node != null &&
               node->IsVisible() &&
               (int)node->Type >= FirstComponentNodeType &&
               ((AtkComponentNode*)node)->GetAsAtkComponentButton() != null;
    }

    private static bool IsFurtherDownLeft(AtkResNode* node, AtkResNode* current)
    {
        return node->ScreenY > current->ScreenY ||
               (node->ScreenY == current->ScreenY &&
                node->ScreenX < current->ScreenX);
    }

    public void Dispose()
    {
        this.ListingWindow.Dispose();
        this.DetachButton();
    }

    #endregion
}
