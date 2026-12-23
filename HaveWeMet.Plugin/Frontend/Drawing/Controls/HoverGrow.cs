using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;
using Glasswork.Effects;

namespace HaveWeMet;

public readonly struct HoverGrow : IDisposable
{
    #region Fields

    public const float ToggleWidth = 44f;
    private const float GrowPixels = 6f;
    private const float MinLift = 1.008f;
    private const float MaxLift = 1.05f;
    private const float NoTurnDegrees = 0.01f;
    private const double SettleSeconds = 0.6;

    #endregion

    #region Properties

    private static Dictionary<uint, Activity> Activities { get; } = [];
    private static bool IsOpen { get; set; }
    private uint Key { get; }
    private bool IsTilting { get; }

    #endregion

    #region Constructors

    private HoverGrow(uint key, bool is_tilting)
    {
        this.Key = key;
        this.IsTilting = is_tilting;
    }

    #endregion

    #region Drawing

    public static HoverGrow BeginForItemWidth(string control_id) => Begin(control_id, ImGui.CalcItemWidth());

    public static HoverGrow BeginForLogicalWidth(string control_id, float logical_width)
    {
        return Begin(control_id, logical_width * ImGuiHelpers.GlobalScale);
    }

    public static HoverGrow Begin(string control_id, float width_pixels)
    {
        if (IsOpen)
        {
            return default;
        }

        IsOpen = true;
        var key = ImGui.GetID(control_id);
        var isTilting = IsActive(key);
        if (isTilting)
        {
            var tilt = new TiltSpec { MaxDegrees = NoTurnDegrees, Lift = LiftFor(width_pixels), Sheen = 0f };
            Gw.BeginTilt(control_id, ref tilt);
        }
        else
        {
            ImGui.BeginGroup();
        }

        return new HoverGrow(key, isTilting);
    }

    public void Dispose()
    {
        if (this.Key == 0)
        {
            return;
        }

        if (this.IsTilting)
        {
            Gw.EndTilt();
        }
        else
        {
            ImGui.EndGroup();
        }

        RememberActivity(this.Key);
        IsOpen = false;
    }

    private static bool IsActive(uint key)
    {
        if (!Activities.TryGetValue(key, out var activity))
        {
            return false;
        }

        return ImGui.IsMouseHoveringRect(activity.Min, activity.Max) || ImGui.GetTime() - activity.LastHovered < SettleSeconds;
    }

    private static void RememberActivity(uint key)
    {
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var previousHover = Activities.TryGetValue(key, out var lastActivity) ? lastActivity.LastHovered : double.MinValue;
        Activities[key] = new Activity(min, max, ImGui.IsMouseHoveringRect(min, max) ? ImGui.GetTime() : previousHover);
    }

    #endregion

    #region Layout

    private static float LiftFor(float width_pixels)
    {
        return Math.Clamp(1f + (GrowPixels * ImGuiHelpers.GlobalScale / Math.Max(width_pixels, 1f)), MinLift, MaxLift);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Activity(Vector2 Min, Vector2 Max, double LastHovered);

    #endregion
}
