using System.Linq;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public static class TargetManagerExtensions
{
    #region Actions

    public static void ToggleTarget(this ITargetManager manager, uint entity_id)
    {
        var clickedObject = Plugin.ObjectTable.SearchById(entity_id);
        if (clickedObject != null)
        {
            manager.Target = manager.Target?.EntityId == clickedObject.EntityId ? null : clickedObject;
        }
    }

    public static void ToggleFocusTarget(this ITargetManager manager, uint entity_id)
    {
        var clickedObject = Plugin.ObjectTable.SearchById(entity_id);
        if (clickedObject != null)
        {
            manager.FocusTarget = manager.FocusTarget?.EntityId == clickedObject.EntityId ? null : clickedObject;
        }
    }

    public static unsafe void OpenPlateWindow(this ITargetManager manager, uint entity_id)
    {
        var plateOwner = Plugin.ObjectTable.FirstOrDefault(o => o.EntityId == entity_id);
        if (plateOwner != null)
        {
            SafeAction.Run(() => AgentCharaCard.Instance()->OpenCharaCard((GameObject*)plateOwner.Address), "Failed to open plate window.");
        }
    }

    public static unsafe void ExamineTarget(this ITargetManager manager, uint entity_id)
    {
        if (Plugin.ObjectTable.Any(o => o.EntityId == entity_id))
        {
            SafeAction.Run(() => AgentInspect.Instance()->ExamineCharacter(entity_id), "Failed to examine target.");
        }
    }

    #endregion
}
