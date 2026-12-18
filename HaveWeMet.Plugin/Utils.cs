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

    /// <summary>
    /// Get the localized string for a resource key.
    /// </summary>
    /// <param name="key">Localization resource name.</param>
    /// <returns>The localized string, or the original if not found.</returns>
    public static string GetLoc(string key)
    {
        return Language.ResourceManager.GetString(key, CurrentCulture) ?? key;
    }

    /// <summary>
    /// Sanitize string to remove unprintable characters (short hand method).
    /// </summary>
    /// <param name="seString">A lumina SeString to sanitize.</param>
    /// <returns>Indicator if player character is valid.</returns>
    public static string Sanitize(ReadOnlySeString se_string)
    {
        return Plugin.PluginInterface.Sanitizer.Sanitize(se_string.ExtractText());
    }

    /// <summary>
    /// Convert a UI color to a Vector4.
    /// </summary>
    /// <param name="col">color.</param>
    /// <returns>vector4.</returns>
    public static Vector4 UiColorToVector4(uint col)
    {
        var fa = (col & 255) / 255f;
        var fb = (col >> 8 & 255) / 255f;
        var fg = (col >> 16 & 255) / 255f;
        var fr = (col >> 24 & 255) / 255f;
        return new Vector4(fr, fg, fb, fa);
    }

    /// <summary>
    /// Checks if two colors are similar in tone.
    /// </summary>
    /// <param name="a">color</param>
    /// <param name="b">color</param>
    /// <param name="tolerance">similarity tolerance</param>
    /// <returns>true if similar</returns>
    public static bool AreColorsSimilar(Vector4 a, Vector4 b, float tolerance = 0.05f)
    {
        return Math.Abs(a.X - b.X) < tolerance &&
               Math.Abs(a.Y - b.Y) < tolerance &&
               Math.Abs(a.Z - b.Z) < tolerance;
    }

    /// <summary>
    /// Calculates the similarity distance between two colors.
    /// </summary>
    /// <param name="a">color</param>
    /// <param name="b">color</param>
    /// <returns>true if similar</returns>
    public static float ColorDistance(Vector4 a, Vector4 b)
    {
        var rDiff = a.X - b.X;
        var gDiff = a.Y - b.Y;
        var bDiff = a.Z - b.Z;
        var aDiff = a.W - b.W;

        return (float)Math.Sqrt(rDiff * rDiff + gDiff * gDiff + bDiff * bDiff + aDiff * aDiff);
    }

    /// <summary>
    /// Converts a color Vector4 to Hue.
    /// </summary>
    /// <param name="color">color</param>
    /// <returns>hue as float</returns>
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

    /// <summary>
    /// Get the plugin version as number.
    /// </summary>
    /// <param name="value">Dalamud plugin interface.</param>
    /// <returns>Plugin version as int.</returns>
    public static int GetPluginVersion(this IDalamudPluginInterface value)
    {
        var version = value.IsTesting ? value.Manifest.TestingAssemblyVersion : value.Manifest.AssemblyVersion;
        return (version!.Major * 1000000) + (version.Minor * 10000) + (version.Build * 100) + version.Revision;
    }

    #endregion
}

/// <summary>
/// A helper class for file operations.
/// </summary>
public static class FileHelper
{
    #region Methods

    /// <summary>
    /// Moves the specified file from the source directory to the destination directory and compresses into a zip file.
    /// </summary>
    /// <param name="sourceDirectory">The source directory.</param>
    /// <param name="fileName">File name including extension.</param>
    /// <param name="destinationDirectory">The destination directory.</param>
    public static void MoveAndCompressFile(string source_directory, string file_name, string destination_directory)
    {
        MoveAndCompressFiles(source_directory, new List<string> { file_name }, destination_directory, $"{file_name}.zip");
    }

    /// <summary>
    /// Moves the specified files from the source directory to the destination directory and compresses them into a zip
    /// file.
    /// </summary>
    /// <param name="sourceDirectory">The source directory.</param>
    /// <param name="fileNames">The list of file names including extensions.</param>
    /// <param name="destinationDirectory">The destination directory.</param>
    /// <param name="outputZipFileName">The output zip file name.</param>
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

    /// <summary>
    /// Compresses the specified file into a zip file with the given destination file name and removes the original
    /// uncompressed file.
    /// </summary>
    /// <param name="filePath">The path of the file to compress.</param>
    /// <param name="destinationFileName">The name of the compressed zip file.</param>
    /// <exception cref="FileNotFoundException">Thrown when the specified file does not exist.</exception>
    public static void CompressFile(string file_path, string destination_file_name)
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

    /// <summary>
    /// Moves all files from the source directory to the destination directory and compresses them into a zip file.
    /// </summary>
    /// <param name="sourceDirectory">The source directory.</param>
    /// <param name="destinationDirectory">The destination directory.</param>
    /// <param name="outputZipFileName">The output zip file name.</param>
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

    /// <summary>
    /// Decompresses the files from the specified zip file and deletes the compressed version.
    /// </summary>
    /// <param name="zipFilePath">The path to the zip file.</param>
    /// <param name="destinationDirectory">The destination directory to extract the files.</param>
    /// <param name="deleteZipFile">Whether to delete zip file after.</param>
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

    /// <summary>
    /// Verifies if the application has read and write access to a specified file.
    /// </summary>
    /// <param name="fileName">The name or path of the file to check.</param>
    /// <returns>True if the application has read and write access, otherwise false.</returns>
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
