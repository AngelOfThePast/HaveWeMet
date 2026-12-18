using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;

namespace HaveWeMet.Handler;

public static unsafe class AddonValues
{
    #region Methods

    public static List<AddonValue> Read(AtkUnitBase* addon)
    {
        var values = new List<AddonValue>(addon->AtkValuesCount);
        for (var index = 0; index < addon->AtkValuesCount; index++)
        {
            var value = addon->AtkValues[index];
            var number = value.Type switch
            {
                AtkValueType.UInt => value.UInt,
                AtkValueType.Int => (uint)value.Int,
                _ => 0u,
            };
            values.Add(new AddonValue(value.GetValueAsString() ?? string.Empty, number));
        }

        return values;
    }

    #endregion
}
