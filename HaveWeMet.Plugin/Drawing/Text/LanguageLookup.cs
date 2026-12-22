using System.Globalization;

namespace HaveWeMet;

public static class LanguageLookup
{
    #region Fields

    public static CultureInfo CurrentCulture = CultureInfo.InvariantCulture;

    #endregion

    #region Methods

    public static string TextOf(string key) => Language.ResourceManager.GetString(key, CurrentCulture) ?? key;

    #endregion
}
