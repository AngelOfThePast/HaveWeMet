using System;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly struct SettingsSection : IDisposable
{
    #region Drawing

    public static void Heading(string title) => Gw.Heading(title);

    public static SettingsSection Begin(string title)
    {
        Heading(title);
        Gw.BeginSection(default, default);
        return new SettingsSection();
    }

    public void Dispose() => Gw.EndSection();

    #endregion
}
