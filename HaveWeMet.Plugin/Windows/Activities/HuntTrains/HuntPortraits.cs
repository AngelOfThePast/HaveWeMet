using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Interface.Textures.TextureWraps;

namespace HaveWeMet;

public static class HuntPortraits
{
    #region Fields

    private const string PicturePattern = "* *.png";
    private const long RecheckMs = 2000;
    private static readonly Dictionary<uint, Portrait> ByNameId = [];
    private static readonly ExpiringValue<Dictionary<string, FileInfo>> FilesByNumber = new(FindFiles, RecheckMs);

    #endregion

    #region Methods

    public static IDalamudTextureWrap? Of(uint name_id)
    {
        return Refresh(name_id).Texture is { IsCompletedSuccessfully: true } loaded ? loaded.Result : null;
    }

    public static void Dispose()
    {
        foreach (var portrait in ByNameId.Values)
        {
            Release(portrait);
        }

        ByNameId.Clear();
    }

    // A picture is named for its mark and ends in the mark's number, such as "Neyoozoteel 12754.png".
    private static Dictionary<string, FileInfo> FindFiles()
    {
        var folder = new DirectoryInfo(Path.Combine(Plugin.PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty, "Resources", "HuntPortraits"));
        return !folder.Exists ? [] : folder.EnumerateFiles(PicturePattern, SearchOption.AllDirectories)
                                           .GroupBy(f => Path.GetFileNameWithoutExtension(f.Name).Split(' ').Last())
                                           .ToDictionary(g => g.Key, g => g.First());
    }

    private static Portrait Refresh(uint name_id)
    {
        if (!ByNameId.TryGetValue(name_id, out var portrait))
        {
            ByNameId[name_id] = portrait = new Portrait();
        }

        var now = Environment.TickCount64;
        if (portrait.CheckedAt != 0 && now - portrait.CheckedAt < RecheckMs)
        {
            return portrait;
        }

        portrait.CheckedAt = now;
        var file = FilesByNumber.Get().GetValueOrDefault(name_id.ToString(CultureInfo.InvariantCulture));
        var writtenAt = file?.LastWriteTimeUtc ?? DateTime.MinValue;
        if (writtenAt == portrait.WrittenAt)
        {
            return portrait;
        }

        Release(portrait);
        portrait.WrittenAt = writtenAt;
        if (file != null)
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
