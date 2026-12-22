using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;
using Glasswork.Effects;

namespace HaveWeMet;

public static class HoverGrow
{
    #region Fields

    public const float ToggleWidth = 44f;
    private const float GrowPixels = 6f;
    private const float MinLift = 1.008f;
    private const float MaxLift = 1.05f;
    private const float NoTurnDegrees = 0.01f;
    private const double SettleSeconds = 0.6;
    private static readonly Dictionary<uint, Activity> Activities = [];
    private static bool IsOpen;

    #endregion

    #region Methods

    public static Scope Begin(string control_id, float width_pixels)
    {
        if (IsOpen)
        {
            return default;
        }

        var key = ImGui.GetID(control_id);
        IsOpen = true;
        if (!IsActive(key))
        {
            ImGui.BeginGroup();
            return new Scope(key, false);
        }

        var tilt = new TiltSpec
        {
            MaxDegrees = NoTurnDegrees,
            Lift = LiftFor(width_pixels),
            Sheen = 0f,
        };
        Gw.BeginTilt(control_id, ref tilt);
        return new Scope(key, true);
    }

    public static Scope BeginForItemWidth(string control_id)
    {
        return Begin(control_id, ImGui.CalcItemWidth());
    }

    public static Scope BeginForLogicalWidth(string control_id, float logical_width)
    {
        return Begin(control_id, logical_width * ImGuiHelpers.GlobalScale);
    }

    private static bool IsActive(uint key)
    {
        return Activities.TryGetValue(key, out var activity) &&
               (ImGui.IsMouseHoveringRect(activity.Min, activity.Max) ||
                ImGui.GetTime() - activity.LastHovered < SettleSeconds);
    }

    private static void Record(uint key)
    {
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var lastHovered = Activities.TryGetValue(key, out var lastActivity) ? lastActivity.LastHovered : double.MinValue;
        if (ImGui.IsMouseHoveringRect(min, max))
        {
            lastHovered = ImGui.GetTime();
        }

        Activities[key] = new Activity(min, max, lastHovered);
    }

    private static float LiftFor(float width_pixels)
    {
        var safeWidth = Math.Max(width_pixels, 1f);
        return Math.Clamp(1f + (GrowPixels * ImGuiHelpers.GlobalScale / safeWidth), MinLift, MaxLift);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Activity(Vector2 Min, Vector2 Max, double LastHovered);

    public readonly struct Scope : IDisposable
    {
        #region Fields

        private readonly uint Key;
        private readonly bool IsTilting;

        #endregion

        #region Constructors

        public Scope(uint key, bool is_tilting)
        {
            this.IsTilting = is_tilting;
            this.Key = key;
        }

        #endregion

        #region Methods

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

            Record(this.Key);
            IsOpen = false;
        }

        #endregion
    }

    #endregion
}
