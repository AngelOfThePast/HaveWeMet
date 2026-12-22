using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public static unsafe class AddonValues
{
    #region Methods

    public static List<AddonValue> Read(AtkUnitBase* addon)
    {
        var values = new List<AddonValue>(addon->AtkValuesCount);
        for (var index = 0; index < addon->AtkValuesCount; index++)
        {
            var atkValue = addon->AtkValues[index];
            var valueNumber = atkValue.Type switch
            {
                AtkValueType.UInt => atkValue.UInt,
                AtkValueType.Int => (uint)atkValue.Int,
                _ => 0u,
            };
            values.Add(new AddonValue(atkValue.GetValueAsString() ?? string.Empty, valueNumber));
        }

        return values;
    }

    #endregion
}
