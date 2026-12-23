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

    #endregion

    #region Properties

    private static Dictionary<uint, Portrait> ByNameId { get; } = [];
    private static ExpiringValue<Dictionary<string, FileInfo>> FilesByNumber { get; } = new(FindFiles, RecheckMs);

    #endregion

    #region Start and Stop

    public static void Dispose()
    {
        foreach (var portrait in ByNameId.Values)
        {
            Release(portrait);
        }

        ByNameId.Clear();
    }

    #endregion

    #region Answers

    public static IDalamudTextureWrap? Of(uint name_id)
    {
        var texture = Refresh(name_id).Texture;
        return texture != null && texture.IsCompletedSuccessfully ? texture.Result : null;
    }

    private static Portrait Refresh(uint name_id)
    {
        if (!ByNameId.TryGetValue(name_id, out var portrait))
        {
            ByNameId[name_id] = portrait = new Portrait();
        }

        var now = Environment.TickCount64;
        if (portrait.CheckedAt == 0 || now - portrait.CheckedAt >= RecheckMs)
        {
            portrait.CheckedAt = now;
            var file = FilesByNumber.Get().GetValueOrDefault(name_id.ToString(CultureInfo.InvariantCulture));
            var writtenAt = file?.LastWriteTimeUtc ?? DateTime.MinValue;
            if (writtenAt != portrait.WrittenAt)
            {
                Release(portrait);
                portrait.WrittenAt = writtenAt;
                portrait.Texture = file == null ? null : Plugin.TextureProvider.CreateFromImageAsync(File.ReadAllBytes(file.FullName));
            }
        }

        return portrait;
    }

    // A picture is named for its mark and ends in the mark's number, such as "Neyoozoteel 12754.png".
    private static Dictionary<string, FileInfo> FindFiles()
    {
        var folder = new DirectoryInfo(Path.Combine(Plugin.PluginInterface.AssemblyLocation.DirectoryName ?? string.Empty, "Frontend", "Resources", "HuntPortraits"));
        return folder.Exists
            ? folder.EnumerateFiles(PicturePattern, SearchOption.AllDirectories)
                    .GroupBy(f => Path.GetFileNameWithoutExtension(f.Name).Split(' ').Last())
                    .ToDictionary(g => g.Key, g => g.First())
            : [];
    }

    private static void Release(Portrait portrait)
    {
        if (portrait.Texture != null && portrait.Texture.IsCompletedSuccessfully)
        {
            portrait.Texture.Result.Dispose();
        }

        portrait.Texture = null;
    }

    #endregion

    #region Nested Classes

    private sealed class Portrait
    {
        #region Properties

        public DateTime WrittenAt { get; set; }

        public long CheckedAt { get; set; }

        public Task<IDalamudTextureWrap>? Texture { get; set; }

        #endregion
    }

    #endregion
}
