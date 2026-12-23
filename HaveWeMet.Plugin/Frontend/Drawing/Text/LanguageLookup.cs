using System.Globalization;

namespace HaveWeMet;

public static class LanguageLookup
{
    #region Properties

    public static CultureInfo CurrentCulture { get; set; } = CultureInfo.InvariantCulture;

    #endregion

    #region Answers

    public static string TextOf(string key) => Language.ResourceManager.GetString(key, CurrentCulture) ?? key;

    #endregion
}
