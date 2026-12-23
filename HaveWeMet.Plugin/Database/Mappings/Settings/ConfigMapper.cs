using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;

namespace HaveWeMet;

public static class ConfigMapper
{
    #region Answers

    public static PluginConfig ToModel(ConfigEntryDTO[] saved_settings)
    {
        var config = new PluginConfig();
        foreach (var property in typeof(PluginConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var savedSettingDTO = saved_settings.FirstOrDefault(s => s.key == property.Name);
            if (savedSettingDTO != null)
            {
                var savedValue = IsPlainText(property) ? Convert.ChangeType(savedSettingDTO.value, property.PropertyType) : JsonConvert.DeserializeObject(savedSettingDTO.value, property.PropertyType);
                property.SetValue(config, savedValue ?? string.Empty);
            }
        }

        return config;
    }

    public static IEnumerable<ConfigEntryDTO> ToDTOs(PluginConfig plugin_config)
    {
        return typeof(PluginConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                   .Where(p => p.GetCustomAttribute<JsonIgnoreAttribute>() == null)
                                   .Select(p => new ConfigEntryDTO { key = p.Name, value = SavedText(p, p.GetValue(plugin_config)) })
                                   .Where(e => !string.IsNullOrEmpty(e.value))
                                   .ToArray();
    }

    private static string SavedText(PropertyInfo property, object? value)
    {
        return IsPlainText(property) ? Convert.ToString(value) ?? string.Empty : JsonConvert.SerializeObject(value);
    }

    #endregion

    #region Helpers

    private static bool IsPlainText(PropertyInfo property)
    {
        return property.PropertyType.IsPrimitive || property.PropertyType == typeof(string);
    }

    #endregion
}
