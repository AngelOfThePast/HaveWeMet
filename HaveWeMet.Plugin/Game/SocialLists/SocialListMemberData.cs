using Dalamud.Utility;

namespace HaveWeMet;

public class SocialListMemberData
{
    #region Properties

    public ulong ContentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public ushort HomeWorld { get; set; }

    public bool IsUnableToRetrieve { get; set; }

    public bool ShouldHaveContentId { get; set; } = true;

    #endregion

    #region Answers

    public bool IsValid()
    {
        var hasValidName = Sheets.IsValidWorld(this.HomeWorld) && this.Name.IsValidCharacterName();
        if (!this.ShouldHaveContentId)
        {
            return hasValidName;
        }

        return this.ContentId != 0 && (string.IsNullOrEmpty(this.Name) ? this.IsUnableToRetrieve : hasValidName);
    }

    #endregion
}
