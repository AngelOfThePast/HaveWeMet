using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Dalamud.Interface.Textures.TextureWraps;

namespace HaveWeMet;

public static class HuntPortraits
{
    #region Fields

    private const string FolderName = "HuntPortraits";
    private const string Extension = ".png";
    private const long RecheckMs = 2000;
    private static readonly Dictionary<uint, Portrait> ByNameId = [];

    #endregion

    #region Methods

    public static IDalamudTextureWrap? Of(uint name_id)
    {
        var portrait = Refresh(name_id);
        return portrait.Texture is { IsCompletedSuccessfully: true } loaded ? loaded.Result : null;
    }

    public static void Dispose()
    {
        foreach (var portrait in ByNameId.Values)
        {
            Release(portrait);
        }

        ByNameId.Clear();
    }

    private static Portrait Refresh(uint name_id)
    {
        if (!ByNameId.TryGetValue(name_id, out var portrait))
        {
            ByNameId[name_id] = portrait = new Portrait();
        }

        var now = Environment.TickCount64;
        if (portrait.CheckedAt != 0 &&
            now - portrait.CheckedAt < RecheckMs)
        {
            return portrait;
        }

        portrait.CheckedAt = now;
        var file = new FileInfo(PathOf(name_id));
        var writtenAt = file.Exists ? file.LastWriteTimeUtc : DateTime.MinValue;
        if (writtenAt == portrait.WrittenAt)
        {
            return portrait;
        }

        Release(portrait);
        portrait.WrittenAt = writtenAt;
        if (file.Exists)
        {
            portrait.Texture = Plugin.TextureProvider.CreateFromImageAsync(File.ReadAllBytes(file.FullName));
        }

        return portrait;
    }

    private static void Release(Portrait portrait)
    {
        if (portrait.Texture is { IsCompletedSuccessfully: true } loaded)
        {
            loaded.Result.Dispose();
        }

        portrait.Texture = null;
    }

    private static string PathOf(uint name_id)
    {
        return Path.Combine(Plugin.PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty, FolderName, name_id + Extension);
    }

    #endregion

    #region Nested Classes

    private sealed class Portrait
    {
        #region Fields

        public DateTime WrittenAt;
        public long CheckedAt;
        public Task<IDalamudTextureWrap>? Texture;

        #endregion
    }

    #endregion
}
