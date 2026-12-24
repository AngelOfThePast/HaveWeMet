using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Client.UI;
using InteropGenerator.Runtime;

namespace ProcessingTests;

// The game itself decides which names are allowed. Here every name is.
public static unsafe class FakeNameCheck
{
    #region Actions

    public static void Start() => UIGlobals.Addresses.IsValidPlayerCharacterName.Value = (nint)(delegate* unmanaged<CStringPointer, byte>)&Allow;

    [UnmanagedCallersOnly]
    private static byte Allow(CStringPointer name) => 1;

    #endregion
}
