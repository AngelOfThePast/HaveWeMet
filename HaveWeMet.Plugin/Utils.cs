using System;
using Dalamud.Plugin;
using Lumina.Text.ReadOnly;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Numerics;

namespace HaveWeMet;

public static class Utils
{
    #region Fields

    public static CultureInfo CurrentCulture = CultureInfo.InvariantCulture;

    #endregion

    #region Methods

    public static string GetLoc(string key)
    {
        return Language.ResourceManager.GetString(key, CurrentCulture) ?? key;
    }

    public static string Sanitize(ReadOnlySeString se_string)
    {
        return Plugin.PluginInterface.Sanitizer.Sanitize(se_string.ExtractText());
    }

    public static Vector4 UiColorToVector4(uint col)
    {
        var fa = (col & 255) / 255f;
        var fb = (col >> 8 & 255) / 255f;
        var fg = (col >> 16 & 255) / 255f;
        var fr = (col >> 24 & 255) / 255f;
        return new Vector4(fr, fg, fb, fa);
    }

    public static bool AreColorsSimilar(Vector4 a, Vector4 b, float tolerance = 0.05f)
    {
        return Math.Abs(a.X - b.X) < tolerance &&
               Math.Abs(a.Y - b.Y) < tolerance &&
               Math.Abs(a.Z - b.Z) < tolerance;
    }

    public static float ColorDistance(Vector4 a, Vector4 b)
    {
        var rDiff = a.X - b.X;
        var gDiff = a.Y - b.Y;
        var bDiff = a.Z - b.Z;
        var aDiff = a.W - b.W;

        return (float)Math.Sqrt(rDiff * rDiff + gDiff * gDiff + bDiff * bDiff + aDiff * aDiff);
    }

    public static float ColorToHue(Vector4 color)
    {
        var r = color.X;
        var g = color.Y;
        var b = color.Z;

        var min = Math.Min(r, Math.Min(g, b));
        var max = Math.Max(r, Math.Max(g, b));

        var delta = max - min;
        var hue = 0f;

        if (!(Math.Abs(delta) > float.Epsilon))
        {
            return hue;
        }

        if (Math.Abs(max - r) < float.Epsilon)
        {
            hue = (g - b) / delta;
        }
        else if (Math.Abs(max - g) < float.Epsilon)
        {
            hue = 2 + ((b - r) / delta);
        }
        else if (Math.Abs(max - b) < float.Epsilon)
        {
            hue = 4 + ((r - g) / delta);
        }

        return ((hue * 60) + 360) % 360;
    }

    public static int GetPluginVersion(this IDalamudPluginInterface plugin_interface)
    {
        var currentVersion = plugin_interface.IsTesting ? plugin_interface.Manifest.TestingAssemblyVersion : plugin_interface.Manifest.AssemblyVersion;
        return (currentVersion!.Major * 1000000) + (currentVersion.Minor * 10000) + (currentVersion.Build * 100) + currentVersion.Revision;
    }

    #endregion
}

public static class FileHelper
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
