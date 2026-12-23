using System;
using System.Text;

namespace HaveWeMet;

public class Backup
{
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

    public string DisplayName
    {
        get
        {
            if (string.IsNullOrEmpty(this.Name))
            {
                return this.Name;
            }

            var nameWithoutExtension = this.Name.EndsWith(".zip", StringComparison.Ordinal) ? this.Name[..^4] : this.Name;
            return TruncateWithEllipsis(nameWithoutExtension, 25);
        }
    }

    #endregion

    #region Methods

    private static string TruncateWithEllipsis(string full_text, int length_limit)
    {
        if (string.IsNullOrEmpty(full_text))
        {
            return string.Empty;
        }

        return full_text.Length > length_limit ? new StringBuilder(full_text, 0, length_limit, length_limit + 3).Append("...").ToString() : full_text;
    }

    #endregion
}
