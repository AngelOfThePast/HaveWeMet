using System;
using System.Linq;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public static class TargetManagerExtension
{
    #region Methods

    public static void ToggleTarget(this ITargetManager manager, uint object_id)
    {
        var obj = Plugin.ObjectCollection.SearchById(object_id);
        if (obj == null)
        {
            return;
        }

        if (manager.Target?.EntityId == obj.EntityId)
        {
            manager.Target = null;
            return;
        }

        manager.Target = obj;
    }

    public static void ToggleFocusTarget(this ITargetManager manager, uint object_id)
    {
        var obj = Plugin.ObjectCollection.SearchById(object_id);
        if (obj == null)
        {
            return;
        }

        if (manager.FocusTarget?.EntityId == obj.EntityId)
        {
            manager.FocusTarget = null;
            return;
        }

        manager.FocusTarget = obj;
    }

    public static unsafe void OpenPlateWindow(this ITargetManager manager, uint object_id)
    {
        var obj = Plugin.ObjectCollection.FirstOrDefault(i => i.EntityId == object_id);
        if (obj == null)
        {
            return;
        }

        try
        {
            AgentCharaCard.Instance()->OpenCharaCard((GameObject*)obj.Address);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to open plate window.");
        }
    }

    public static unsafe void ExamineTarget(this ITargetManager manager, uint object_id)
    {
        var obj = Plugin.ObjectCollection.FirstOrDefault(i => i.EntityId == object_id);
        if (obj == null)
        {
            return;
        }

        try
        {
            AgentInspect.Instance()->ExamineCharacter(object_id);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to examine target.");
        }
    }

    #endregion
}
