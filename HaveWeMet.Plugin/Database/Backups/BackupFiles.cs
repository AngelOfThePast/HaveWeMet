using System.IO;
using System.IO.Compression;

namespace HaveWeMet;

public static class BackupFiles
{
    #region Fields

    private const string UnfinishedZip = "unfinished.tmp";

    #endregion

    #region Add

    public static void CompressAndDeleteFile(string file_path, string zip_file_name)
    {
        var folder = Path.GetDirectoryName(file_path) ?? ".";
        var unfinishedPath = Path.Combine(folder, UnfinishedZip);
        try
        {
            Compress(file_path, unfinishedPath);
            File.Move(unfinishedPath, Path.Combine(folder, zip_file_name), true);
        }
        finally
        {
            File.Delete(file_path);
        }
    }

    // A zip only gets its real name once it is whole, so one that was cut off is never taken for a backup.
    private static void Compress(string file_path, string zip_path)
    {
        File.Delete(zip_path);
        using var zip = ZipFile.Open(zip_path, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(file_path, Path.GetFileName(file_path));
    }

    #endregion
}
