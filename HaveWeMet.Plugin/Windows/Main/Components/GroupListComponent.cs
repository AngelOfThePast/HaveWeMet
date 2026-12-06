using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public class GroupListComponent : ViewComponent
{
    private const string TodoHeading = "To do";
    private const float TopSpacing = 1f;

    private static readonly string[] Todos =
    [
        "List every group with its player count",
        "Select a group to see its players",
        "Show how each player joined the group: added by you, a default, or a list sync",
        "Open a player from the group's list",
        "Search within a group",
        "Show the tags a group stamps once tag stamping exists",
    ];

    public override void Draw()
    {
        ImGuiHelpers.ScaledDummy(TopSpacing);
        ImGui.TextDisabled(TodoHeading);
        foreach (var todo in Todos)
        {
            ImGui.Bullet();
            ImGui.SameLine();
            Helper.TextWrapped(todo);
        }
    }
}
