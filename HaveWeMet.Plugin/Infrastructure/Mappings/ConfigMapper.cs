using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;

namespace HaveWeMet;

public static class ConfigMapper
{
    #region Methods

    public static PluginConfig ToModel(ConfigEntryDTO[] config_entry_dt_os)
    {
        Plugin.PluginLog.Verbose("Entering ConfigMapper.ToModel()");
        var config = new PluginConfig();
        foreach (var property in typeof(PluginConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var savedSettingDTO = config_entry_dt_os.FirstOrDefault(d => d.key == property.Name);
            if (savedSettingDTO == null)
            {
                continue;
            }

            object typedValue;
            if (property.PropertyType.IsPrimitive || property.PropertyType == typeof(string))
            {
                typedValue = Convert.ChangeType(savedSettingDTO.value, property.PropertyType);
            }
            else
            {
                typedValue = JsonConvert.DeserializeObject(savedSettingDTO.value, property.PropertyType) ?? string.Empty;
            }

            property.SetValue(config, typedValue);
        }

        return config;
    }

    public static IEnumerable<ConfigEntryDTO> ToDTOs(PluginConfig plugin_config)
    {
        Plugin.PluginLog.Verbose("Entering ConfigMapper.ToDTOs()");

        var configEntryDTOs = new List<ConfigEntryDTO>();
        foreach (var property in typeof(PluginConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetCustomAttribute<JsonIgnoreAttribute>() != null)
            {
                continue;
            }

            var propertyValue = property.GetValue(plugin_config);

            string savedValue;
            if (property.PropertyType.IsPrimitive || property.PropertyType == typeof(string))
            {
                savedValue = Convert.ToString(propertyValue) ?? string.Empty;
            }
            else
            {
                savedValue = JsonConvert.SerializeObject(propertyValue);
            }

            if (!string.IsNullOrEmpty(savedValue))
            {
                configEntryDTOs.Add(new ConfigEntryDTO { key = property.Name, value = savedValue });
            }
        }

        return configEntryDTOs.ToArray();
    }

    #endregion
}
