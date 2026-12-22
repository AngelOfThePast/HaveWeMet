using System.Linq;
using System.Numerics;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class AddPlayerComponent : ViewComponent
{
    #region Fields

    private readonly uint[] WorldIds;
    private readonly string[] WorldNames;
    private int SelectedWorld;
    private string AddPlayerInput = string.Empty;
    private bool ShowInvalidNameError;
    private bool ShowInvalidWorldError;
    private bool ShowDuplicatePlayerError;
    private bool ShowSuccessMessage;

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

    #region Methods

    public override void Draw()
    {
        using var child = ImRaii.Child("###AddPlayerManually", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        Helper.TextWrapped(Language.AddPlayerInstructions);
        ImGuiHelpers.ScaledDummy(3f);
        ImGui.SetNextItemWidth(150f * ImGuiHelpers.GlobalScale);
        if (ImGui.InputText(Language.PlayerName, ref this.AddPlayerInput, 30))
        {
            this.ShowSuccessMessage = false;
        }

        if (Helper.Combo(Language.PlayerWorld, ref this.SelectedWorld, this.WorldNames, 150))
        {
            this.ShowSuccessMessage = false;
        }

        ImGuiHelpers.ScaledDummy(10f);
        if (GlassControls.Button(Language.AddPlayer))
        {
            this.ShowInvalidNameError = false;
            this.ShowInvalidWorldError = false;
            this.ShowDuplicatePlayerError = false;

            if (this.SelectedWorld == 0)
            {
                this.ShowInvalidWorldError = true;
            }
            else if (this.AddPlayerInput.IsValidCharacterName())
            {
                var worldId = this.WorldIds[this.SelectedWorld];
                var existingPlayer = ServiceContext.PlayerDataService.GetPlayer(this.AddPlayerInput, worldId);
                if (existingPlayer != null)
                {
                    this.ShowDuplicatePlayerError = true;
                }
                else
                {
                    PlayerProcessService.CreateNewPlayer(this.AddPlayerInput, worldId, 0, false);
                    this.AddPlayerInput = string.Empty;
                    this.ShowSuccessMessage = true;
                }
            }
            else
            {
                this.ShowInvalidNameError = true;
            }
        }

        ImGui.Spacing();
        if (this.ShowInvalidWorldError)
        {
            Helper.TextColored(ImGuiColors.DPSRed, Language.NoWorldError);
        }
        else if (this.ShowInvalidNameError)
        {
            Helper.TextColored(ImGuiColors.DPSRed, Language.InvalidNameError);
        }
        else if (this.ShowDuplicatePlayerError)
        {
            Helper.TextColored(ImGuiColors.DPSRed, Language.DuplicatePlayerError);
        }
        else if (this.ShowSuccessMessage)
        {
            Helper.TextColored(ImGuiColors.HealerGreen, Language.PlayerAddedSuccessfully);
        }
    }

    #endregion
}
