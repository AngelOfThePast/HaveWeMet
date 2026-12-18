using System;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly struct SettingsSection : IDisposable
{
    #region Methods

    public static SettingsSection Begin(string title)
    {
        Heading(title);
        Gw.BeginSection(default, default);
        return new SettingsSection();
    }

    public static void Heading(string title)
    {
        Gw.Heading(title);
    }

    public void Dispose()
    {
        Gw.EndSection();
    }

    #endregion
}
