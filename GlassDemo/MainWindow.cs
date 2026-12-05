using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork;
using Glasswork.Backend;
using Glasswork.Dalamud;

namespace GlassDemo;

internal sealed class MainWindow
{
    private const float Radius = 24f;
    private const float Padding = 20f;
    private const float GlassAmount = 0.5f;
    private const float SliderWidth = 180f;
    private const float DefaultVolume = 0.65f;
    private const float VolumeStep = 0.01f;
    private const string PercentFormat = "0%";
    private const ImGuiWindowFlags WindowFlags = ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoTitleBar |
                                                 ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar |
                                                 ImGuiWindowFlags.NoScrollWithMouse;
    private static readonly Vector2 InitialSize = new(420f, 380f);

    private readonly GlassworkHost host;
    private bool open;
    private bool alertsEnabled = true;
    private float alertVolume = DefaultVolume;

    public MainWindow(GlassworkHost host)
    {
        this.host = host;
    }

    public void Open() => open = true;

    public void Toggle() => open = !open;

    public void Draw()
    {
        if (!open)
        {
            return;
        }

        var scale = host.Scale;
        ImGui.SetNextWindowSize(InitialSize * scale, ImGuiCond.FirstUseEver);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, Radius * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Padding, Padding) * scale);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, 0u);
        var shown = ImGui.Begin("GlassDemo"u8, ref open, WindowFlags);
        ImGui.PopStyleColor(3);
        ImGui.PopStyleVar(3);
        if (shown)
        {
            DrawContents();
        }

        ImGui.End();
    }

    private void DrawContents()
    {
        var look = host.Look;
        host.DrawWindowBackground(Radius, GlassAmount, look.IsLight);
        Gw.Heading("GlassDemo"u8);
        Gw.TextWrapped("Glass behind this window, Glasswork's drop-in widgets in front of it. Drag empty space to move it."u8, TextRole.Footnote, look.SecondaryLabel);
        if (Gw.BeginSection("Alerts"u8, "Save posts a toast, which the host draws at the end of the frame."u8))
        {
            Gw.BeginRow("Enable alerts"u8);
            Gw.Toggle(ref alertsEnabled, "##alerts"u8);
            Gw.EndRow();
            Gw.BeginRow("Volume"u8);
            ImGui.SetNextItemWidth(SliderWidth * Frame.Scale);
            Gw.Slider(ref alertVolume, 0f, 1f, "##volume"u8, VolumeStep, PercentFormat);
            Gw.EndRow();
            if (Gw.Button("Save"u8, ButtonStyle.Prominent))
            {
                Gw.Toast("Settings saved"u8, ToastKind.Success);
            }
        }

        Gw.EndSection();
        if (Gw.Button("Close"u8))
        {
            open = false;
        }
    }
}
