using System.Linq;
using System.Numerics;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class AddPlayerComponent : ComponentBase
{
    #region Fields

    private int SelectedWorld;
    private string AddPlayerInput = string.Empty;

    #endregion

    #region Properties

    private uint[] WorldIds { get; }
    private string[] WorldNames { get; }
    private string ErrorMessage { get; set; } = string.Empty;
    private bool WasPlayerAdded { get; set; }

    #endregion

    #region Constructors

    public AddPlayerComponent()
    {
        this.WorldIds = Sheets.WorldLookup.Select(p => p.Value.Id)
                                          .Prepend(0u)
                                          .ToArray();
        this.WorldNames = Sheets.WorldLookup.Select(p => p.Value.Name)
                                            .Prepend(string.Empty)
                                            .ToArray();
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        using var child = ImRaii.Child("###AddPlayerManually", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        PanelText.Wrapped(Language.AddPlayerInstructions);
        ImGuiHelpers.ScaledDummy(3f);
        ImGui.SetNextItemWidth(150f * ImGuiHelpers.GlobalScale);
        if (ImGui.InputText(Language.PlayerName, ref this.AddPlayerInput, 30))
        {
            this.WasPlayerAdded = false;
        }

        if (Dropdown.DrawRow(Language.PlayerWorld, ref this.SelectedWorld, this.WorldNames, 150))
        {
            this.WasPlayerAdded = false;
        }

        ImGuiHelpers.ScaledDummy(10f);
        if (GlassControls.Button(Language.AddPlayer))
        {
            this.AddPlayer();
        }

        ImGui.Spacing();
        if (this.ErrorMessage.Length > 0)
        {
            PanelText.Colored(ImGuiColors.DPSRed, this.ErrorMessage);
        }
        else if (this.WasPlayerAdded)
        {
            PanelText.Colored(ImGuiColors.HealerGreen, Language.PlayerAddedSuccessfully);
        }
    }

    #endregion

    #region Actions

    private void AddPlayer()
    {
        var worldId = this.WorldIds[this.SelectedWorld];
        if (this.SelectedWorld == 0)
        {
            this.ErrorMessage = Language.NoWorldError;
        }
        else if (!this.AddPlayerInput.IsValidCharacterName())
        {
            this.ErrorMessage = Language.InvalidNameError;
        }
        else if (ServiceContext.PlayerDataService.GetPlayer(this.AddPlayerInput, worldId) != null)
        {
            this.ErrorMessage = Language.DuplicatePlayerError;
        }
        else
        {
            PlayerTrackingService.CreateNewPlayer(this.AddPlayerInput, worldId, 0, false);
            this.AddPlayerInput = string.Empty;
            this.ErrorMessage = string.Empty;
            this.WasPlayerAdded = true;
        }
    }

    #endregion
}
