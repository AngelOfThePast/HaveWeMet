using System;
using System.Collections.Generic;
using System.Globalization;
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
                SafeAction.Run(() => property.SetValue(config, SavedValue(property, savedSettingDTO.value)), $"Failed to read the setting {property.Name}, so it is back to its default.");
            }
        }

        return config;
    }

    private static object SavedValue(PropertyInfo property, string saved_text)
    {
        var savedValue = IsPlainText(property) ? Convert.ChangeType(saved_text, property.PropertyType, CultureInfo.InvariantCulture) : JsonConvert.DeserializeObject(saved_text, property.PropertyType);
        return savedValue ?? string.Empty;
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
        return IsPlainText(property) ? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty : JsonConvert.SerializeObject(value);
    }

    #endregion

    #region Helpers

    private static bool IsPlainText(PropertyInfo property)
    {
        return property.PropertyType.IsPrimitive || property.PropertyType == typeof(string);
    }

    #endregion
}
