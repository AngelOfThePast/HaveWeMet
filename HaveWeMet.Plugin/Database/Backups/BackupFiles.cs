using System.IO;
using System.IO.Compression;

namespace HaveWeMet;

public static class BackupFiles
{
    #region Add

    public static void CompressAndDeleteFile(string file_path, string zip_file_name)
    {
        if (!File.Exists(file_path))
        {
            throw new FileNotFoundException($"The file '{file_path}' does not exist.");
        }

        var tempDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(tempDirectory);
        File.Move(file_path, Path.Combine(tempDirectory, Path.GetFileName(file_path)));

        var zipFilePath = Path.Combine(Path.GetDirectoryName(file_path) ?? ".", zip_file_name);
        File.Delete(zipFilePath);
        ZipFile.CreateFromDirectory(tempDirectory, zipFilePath);
        Directory.Delete(tempDirectory, true);
    }

    #endregion
}
