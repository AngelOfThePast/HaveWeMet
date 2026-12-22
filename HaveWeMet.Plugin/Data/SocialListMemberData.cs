using Dalamud.Utility;

namespace HaveWeMet;

public class SocialListMemberData
{
    #region Fields

    public ulong ContentId;
    public string Name = string.Empty;
    public ushort HomeWorld;
    public bool IsUnableToRetrieve;
    public bool ShouldHaveContentId = true;

    #endregion

    #region Methods

    public bool IsValid()
    {
        if (!this.ShouldHaveContentId)
        {
            return Sheets.IsValidWorld(this.HomeWorld) &&
                   this.Name.IsValidCharacterName();
        }

        if (this.ContentId == 0)
        {
            return false;
        }

        // If the player's name is null or empty, the player is valid only if they are marked as unable to retrieve.
        if (string.IsNullOrEmpty(this.Name))
        {
            return this.IsUnableToRetrieve;
        }

        return Sheets.IsValidWorld(this.HomeWorld) &&
               this.Name.IsValidCharacterName();
    }

    #endregion
}
