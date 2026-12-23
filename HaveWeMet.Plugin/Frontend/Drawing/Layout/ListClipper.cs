using System;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public sealed unsafe class ListClipper : IDisposable
{
    #region Properties

    private ImGuiListClipperPtr Clipper { get; }
    public int DisplayStart => this.Clipper.DisplayStart;
    public int DisplayEnd => this.Clipper.DisplayEnd;
    public float ItemsHeight => this.Clipper.ItemsHeight;

    #endregion

    #region Constructors

    public ListClipper(int item_count)
    {
        this.Clipper = new ImGuiListClipperPtr(ImGuiNative.ImGuiListClipper());
        this.Clipper.Begin(item_count, 0f);
    }

    #endregion

    #region Drawing

    public bool Step() => this.Clipper.Step();

    public void Dispose() => this.Clipper.Destroy();

    #endregion
}
