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
    private const uint ButtonNodeId = 100_000;
    private const float HeightAboveJoinPartyButton = 244f;
    private const int FirstComponentNodeType = 1000;
    private const float AllianceLabelHeight = 14f;
    private const float NotPlaced = -1f;

    #endregion

    #region Properties

    private AddonController<AtkUnitBase> ListingWindow { get; }
    private TextButtonNode? Button { get; set; }
    private float PlacedRowsShift { get; set; } = NotPlaced;

    #endregion

    #region Constructors

    public PartyFinderButton()
    {
        this.ListingWindow = new AddonController<AtkUnitBase>
        {
            AddonName = ListingWindowName,
            OnUpdate = this.ShowButton,
            OnFinalize = _ => this.DetachButton(),
        };
    }

    #endregion

    #region Start and Stop

    public Task EnableAsync() => this.ListingWindow.EnableAsync();

    private void DetachButton()
    {
        this.Button?.Dispose();
        this.Button = null;
        this.PlacedRowsShift = NotPlaced;
    }

    public void Dispose()
    {
        this.ListingWindow.Dispose();
        this.DetachButton();
    }

    #endregion

    #region Game Events

    private void ShowButton(AtkUnitBase* window)
    {
        var joinParty = FindJoinPartyButton(window);
        if (joinParty == null)
        {
            return;
        }

        this.Button ??= AttachButton(joinParty);
        this.Button.IsVisible = ServiceContext.ConfigService.GetConfig().ShowPartyFinderButton;
        this.PlaceButton(this.Button, window, (AtkResNode*)joinParty);
    }

    private static TextButtonNode AttachButton(AtkComponentNode* join_party)
    {
        var joinPartyNode = (AtkResNode*)join_party;
        var button = new TextButtonNode
        {
            NodeId = ButtonNodeId,
            String = Language.PartyFinderButtonLabel,
            TextTooltip = Language.PartyFinderButtonTooltip,
            Size = new Vector2(joinPartyNode->Width, joinPartyNode->Height),
        };

        button.OnClick = GuiController.ShowPartyFinderPlayers;
        button.AttachNode(join_party, NodePosition.AfterTarget);
        return button;
    }

    private void PlaceButton(TextButtonNode button, AtkUnitBase* window, AtkResNode* join_party)
    {
        var top = float.MaxValue;
        var bottom = float.MinValue;
        for (var index = 0; index < window->UldManager.NodeListCount; index++)
        {
            var node = window->UldManager.NodeList[index];
            if (IsPartyRowButton(node, join_party))
            {
                top = Math.Min(top, node->ScreenY);
                bottom = Math.Max(bottom, node->ScreenY);
            }
        }

        var rowsShift = top >= bottom ? 0f : ((bottom - top) / window->Scale) + AllianceLabelHeight;
        button.Position = new Vector2(join_party->X, join_party->Y - HeightAboveJoinPartyButton - rowsShift);
        if (rowsShift != this.PlacedRowsShift)
        {
            this.PlacedRowsShift = rowsShift;
            Plugin.PluginLog.Information($"[PartyFinder] Placed the Have we met? button {rowsShift} higher for the listing's extra party rows.");
        }
    }

    private static bool IsPartyRowButton(AtkResNode* node, AtkResNode* bottom_button)
    {
        var isOtherButton = IsVisibleButton(node) && node->NodeId != ButtonNodeId;
        return isOtherButton && node->Width == bottom_button->Width && node->Height == bottom_button->Height && node->ScreenY < bottom_button->ScreenY - 1f;
    }

    private static AtkComponentNode* FindJoinPartyButton(AtkUnitBase* window)
    {
        AtkResNode* joinParty = null;
        for (var index = 0; index < window->UldManager.NodeListCount; index++)
        {
            var node = window->UldManager.NodeList[index];
            var isOtherButton = IsVisibleButton(node) && node->NodeId != ButtonNodeId;
            joinParty = isOtherButton && (joinParty == null || IsFurtherDownLeft(node, joinParty)) ? node : joinParty;
        }

        return (AtkComponentNode*)joinParty;
    }

    private static bool IsVisibleButton(AtkResNode* node)
    {
        var isVisibleComponent = node != null && node->IsVisible() && (int)node->Type >= FirstComponentNodeType;
        return isVisibleComponent && ((AtkComponentNode*)node)->GetAsAtkComponentButton() != null;
    }

    private static bool IsFurtherDownLeft(AtkResNode* node, AtkResNode* current)
    {
        return node->ScreenY > current->ScreenY || (node->ScreenY == current->ScreenY && node->ScreenX < current->ScreenX);
    }

    #endregion
}
