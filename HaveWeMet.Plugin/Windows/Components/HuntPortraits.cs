using System.Collections.Generic;
using System.IO;
using Dalamud.Interface.Textures.TextureWraps;

namespace HaveWeMet.Windows.Components;

public static class HuntPortraits
{
    private const string FolderName = "HuntPortraits";
    private const string Extension = ".png";
    private static readonly Dictionary<uint, string?> PathByNameId = [];

    public static IDalamudTextureWrap? Of(uint nameId)
    {
        if (PathOf(nameId) is not { } path)
            return null;

        var texture = Plugin.TextureProvider.GetFromFile(path).GetWrapOrEmpty();
        return texture.Size.X > 0 && texture.Size.Y > 0 ? texture : null;
    }

    public static bool Exists(uint nameId) => PathOf(nameId) != null;

    private static string? PathOf(uint nameId)
    {
        if (PathByNameId.TryGetValue(nameId, out var known))
            return known;

        var folder = Plugin.PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty;
        var path = Path.Combine(folder, FolderName, nameId + Extension);
        var found = File.Exists(path) ? path : null;
        PathByNameId[nameId] = found;
        return found;
    }
}
