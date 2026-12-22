using System.Collections.Generic;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;

namespace HaveWeMet;

public static class ChatGuiExtensions
{
    #region Methods

    public static void PluginPrintNotice(this IChatGui chat_gui, IEnumerable<Payload> payloads)
    {
        var builder = new SeStringBuilder();
        builder.AddUiForeground(548);
        builder.AddText($"[{Plugin.PluginInterface.InternalName}] ");
        builder.Append(payloads);
        builder.AddUiForegroundOff();

        chat_gui.Print(new XivChatEntry
        {
            Message = builder.BuiltString,
            Type = XivChatType.Notice,
        });
    }

    #endregion
}
