using System.IO;

namespace HaveWeMet;

public class Backup
{
    #region Fields

    private const int MaxNameLength = 25;

    #endregion

    #region Properties

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    public BackupType BackupType { get; init; } = BackupType.Automatic;

    public string Name { get; init; } = string.Empty;

    public long Size { get; set; }

    public bool IsRestorable { get; init; } = true;

    public bool IsProtected { get; set; }

    public string Notes { get; set; } = string.Empty;

    public string DisplayName => Shortened(Path.GetFileNameWithoutExtension(this.Name));

    #endregion

    #region Answers

    private static string Shortened(string backup_name)
    {
        return backup_name.Length > MaxNameLength ? $"{backup_name[..MaxNameLength]}..." : backup_name;
    }

    #endregion
}
