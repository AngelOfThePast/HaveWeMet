using System.Buffers.Binary;
using HaveWeMet;
using Lumina.Data.Files;

namespace ProcessingTests;

// Saves one of the game's own pictures as a file Paint can open, to read places in it from: dotnet run -- picture "ui/uld/MobHunt6_hr1.tex"
public static class GamePictureSaver
{
    private const int HeaderSize = 54;
    private const int BytesPerPixel = 4;
    private const int Backdrop = 128;

    #region Actions

    public static int Save(string path)
    {
        FakeGame.Start();
        FakeGame.DeleteFolder();
        if (!path.EndsWith(".tex") || !Plugin.DataManager.FileExists(path))
        {
            Console.WriteLine($"The game has no picture called \"{path}\"");
            return 1;
        }

        var picture = Plugin.DataManager.GetFile<TexFile>(path)!;
        var (width, height) = ((int)picture.Header.Width, (int)picture.Header.Height);
        var folder = Directory.CreateDirectory(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "Pictures")));
        var saved = Path.Combine(folder.FullName, $"{Path.GetFileNameWithoutExtension(path)}.bmp");
        File.WriteAllBytes(saved, [.. Header(width, height), .. OnBackdrop(picture.ImageData)]);
        Console.WriteLine($"Saved {width} x {height} picture: {saved}");
        return 0;
    }

    private static byte[] Header(int width, int height)
    {
        var header = new byte[HeaderSize];
        header[0] = (byte)'B';
        header[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(2), HeaderSize + (width * height * BytesPerPixel));
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(10), HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(14), 40);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(18), width);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(22), -height);
        BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(26), 1);
        BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(28), BytesPerPixel * 8);
        return header;
    }

    // Paint can't show see-through parts, so they are filled in with gray.
    private static byte[] OnBackdrop(byte[] pixels)
    {
        var filled = new byte[pixels.Length];
        for (var index = 0; index < pixels.Length; index += BytesPerPixel)
        {
            var alpha = pixels[index + 3];
            for (var color = 0; color < 3; color++)
            {
                filled[index + color] = (byte)(((pixels[index + color] * alpha) + (Backdrop * (byte.MaxValue - alpha))) / byte.MaxValue);
            }

            filled[index + 3] = byte.MaxValue;
        }

        return filled;
    }

    #endregion
}
