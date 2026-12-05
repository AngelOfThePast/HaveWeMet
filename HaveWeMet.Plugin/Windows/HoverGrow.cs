using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;
using Glasswork.Effects;

namespace HaveWeMet.Windows;

public static class HoverGrow
{
    public const float ToggleWidth = 44f;

    private const float GrowPixels = 6f;
    private const float MinLift = 1.008f;
    private const float MaxLift = 1.05f;
    private const float NoTurnDegrees = 0.01f;

    private static bool IsOpen;

    public static Scope Begin(string id, float widthPixels)
    {
        if (IsOpen)
            return default;

        var spec = new TiltSpec
        {
            MaxDegrees = NoTurnDegrees,
            Lift = LiftFor(widthPixels),
            Sheen = 0f,
        };
        Gw.BeginTilt(id, ref spec);
        IsOpen = true;
        return new Scope(true);
    }

    public static Scope BeginForItemWidth(string id) => Begin(id, ImGui.CalcItemWidth());

    public static Scope BeginForLogicalWidth(string id, float logicalWidth) => Begin(id, logicalWidth * ImGuiHelpers.GlobalScale);

    private static float LiftFor(float widthPixels)
    {
        var width = Math.Max(widthPixels, 1f);
        return Math.Clamp(1f + (GrowPixels * ImGuiHelpers.GlobalScale / width), MinLift, MaxLift);
    }

    public readonly struct Scope(bool isActive) : IDisposable
    {
        public void Dispose()
        {
            if (!isActive)
                return;

            Gw.EndTilt();
            IsOpen = false;
        }
    }
}
