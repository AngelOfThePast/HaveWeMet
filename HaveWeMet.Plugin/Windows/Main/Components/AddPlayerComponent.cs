using System.Linq;
using System.Numerics;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Domain;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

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
        WorldIds = Sheets.Worlds.Select(pair => pair.Value.Id).Prepend(0u).ToArray();
        WorldNames = Sheets.Worlds.Select(pair => pair.Value.Name).Prepend(string.Empty).ToArray();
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
        if (ImGui.InputText(Language.PlayerName, ref AddPlayerInput, 30))
        {
            ShowSuccessMessage = false;
        }

        if (Helper.Combo(Language.PlayerWorld, ref SelectedWorld, WorldNames, 150))
        {
            ShowSuccessMessage = false;
        }

        ImGuiHelpers.ScaledDummy(10f);
        if (GlassControls.Button(Language.AddPlayer))
        {
            ShowInvalidNameError = false;
            ShowInvalidWorldError = false;
            ShowDuplicatePlayerError = false;

            if (SelectedWorld == 0)
            {
                ShowInvalidWorldError = true;
            }
            else if (AddPlayerInput.IsValidCharacterName())
            {
                var worldId = WorldIds[SelectedWorld];
                var existingPlayer = ServiceContext.PlayerDataService.GetPlayer(AddPlayerInput, worldId);
                if (existingPlayer != null)
                {
                    ShowDuplicatePlayerError = true;
                }
                else
                {
                    PlayerProcessService.CreateNewPlayer(AddPlayerInput, worldId, 0, false);
                    AddPlayerInput = string.Empty;
                    ShowSuccessMessage = true;
                }
            }
            else
            {
                ShowInvalidNameError = true;
            }
        }

        ImGui.Spacing();
        if (ShowInvalidWorldError)
        {
            Helper.TextColored(ImGuiColors.DPSRed, Language.NoWorldError);
        }
        else if (ShowInvalidNameError)
        {
            Helper.TextColored(ImGuiColors.DPSRed, Language.InvalidNameError);
        }
        else if (ShowDuplicatePlayerError)
        {
            Helper.TextColored(ImGuiColors.DPSRed, Language.DuplicatePlayerError);
        }
        else if (ShowSuccessMessage)
        {
            Helper.TextColored(ImGuiColors.HealerGreen, Language.PlayerAddedSuccessfully);
        }
    }

    #endregion
}
