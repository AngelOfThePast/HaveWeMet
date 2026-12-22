using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace HaveWeMet;

public static class BackupFiles
{
    #region Methods

    public static void MoveAndCompressFile(string source_directory, string file_name, string destination_directory)
    {
        MoveAndCompressFiles(source_directory, new List<string> { file_name }, destination_directory, $"{file_name}.zip");
    }

    public static void MoveAndCompressFiles(string source_directory, List<string> file_names, string destination_directory, string output_zip_file_name)
    {
        if (!Directory.Exists(destination_directory))
        {
            Directory.CreateDirectory(destination_directory);
        }

        var tempDirectory = Path.Combine(destination_directory, "temp");
        if (!Directory.Exists(tempDirectory))
        {
            Directory.CreateDirectory(tempDirectory);
        }

        foreach (var fileName in file_names)
        {
            var sourceFile = Path.Combine(source_directory, fileName);
            var destinationFile = Path.Combine(tempDirectory, fileName);

            if (File.Exists(sourceFile))
            {
                File.Move(sourceFile, destinationFile);
            }
        }

        var zipFilePath = Path.Combine(destination_directory, output_zip_file_name);
        if (File.Exists(zipFilePath))
        {
            File.Delete(zipFilePath);
        }

        ZipFile.CreateFromDirectory(tempDirectory, zipFilePath);

        Directory.Delete(tempDirectory, true);
    }

    public static void CompressAndDeleteFile(string file_path, string destination_file_name)
    {
        if (!File.Exists(file_path))
        {
            throw new FileNotFoundException($"The file '{file_path}' does not exist.");
        }

        var tempDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(tempDirectory);

        var fileName = Path.GetFileName(file_path);
        var destinationFile = Path.Combine(tempDirectory, fileName);

        File.Move(file_path, destinationFile);

        var zipFilePath = Path.Combine(Path.GetDirectoryName(file_path) ?? ".", destination_file_name);

        if (File.Exists(zipFilePath))
        {
            File.Delete(zipFilePath);
        }

        ZipFile.CreateFromDirectory(tempDirectory, zipFilePath);

        Directory.Delete(tempDirectory, true);
    }

    public static void MoveAndCompressDirectory(string source_directory, string destination_directory, string output_zip_file_name)
    {
        if (!Directory.Exists(destination_directory))
        {
            Directory.CreateDirectory(destination_directory);
        }

        var zipFilePath = Path.Combine(destination_directory, output_zip_file_name);
        if (File.Exists(zipFilePath))
        {
            File.Delete(zipFilePath);
        }

        ZipFile.CreateFromDirectory(source_directory, zipFilePath);

        if (File.Exists(zipFilePath))
        {
            Directory.Delete(source_directory, true);
        }
    }

    public static void MoveAndDecompressFiles(string zip_file_path, string destination_directory, bool delete_zip_file = true)
    {
        if (File.Exists(zip_file_path))
        {
            ZipFile.ExtractToDirectory(zip_file_path, destination_directory);
            if (delete_zip_file)
            {
                File.Delete(zip_file_path);
            }
        }
        else
        {
            throw new FileNotFoundException($"Zip file does not exist: {zip_file_path}.");
        }
    }

    public static bool VerifyFileAccess(string file_name)
    {
        try
        {
            // If the file does not exist, assume we have access to create it
            if (!File.Exists(file_name))
            {
                return true;
            }

            // If the file exists, try to open it with write access and sharing read access
            using (new FileStream(file_name, FileMode.Open, FileAccess.Write, FileShare.Read))
            {
                // If successful, we have write access to the file
                return true;
            }
        }
        catch (Exception)
        {
            // If an exception occurs, we don't have access to the file
            return false;
        }
    }

    #endregion
}
