using System;
using System.Collections.Generic;
using AutoMapper;
using Newtonsoft.Json;

namespace HaveWeMet;

public class PlayerConfigMappingProfile : Profile
{
    #region Constructors

    public PlayerConfigMappingProfile()
    {
        this.CreateMap<PlayerConfig, PlayerConfigDTO>()
            .ForMember(dest => dest.id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.created, opt => opt.MapFrom(src => src.Created))
            .ForMember(dest => dest.updated, opt => opt.MapFrom(src => src.Updated))
            .ForMember(dest => dest.player_config_type, opt => opt.MapFrom(src => src.PlayerConfigType))
            .ForMember(dest => dest.player_id, opt => opt.MapFrom(src => src.PlayerId))
            .ForMember(dest => dest.category_id, opt => opt.MapFrom(src => src.CategoryId))
            .ForMember(dest => dest.player_list_name_color, opt => opt.MapFrom(src => JsonConvert.SerializeObject(src.PlayerListNameColor)))
            .ForMember(dest => dest.player_list_icons, opt => opt.MapFrom(src => JsonConvert.SerializeObject(src.ListIcons)))
            .ForMember(dest => dest.nameplate_mark, opt => opt.MapFrom(src => JsonConvert.SerializeObject(src.NameplateMark)))
            .ForMember(dest => dest.nameplate_mark_placement, opt => opt.MapFrom(src => JsonConvert.SerializeObject(src.NameplateMarkPlacement)))
            .ForMember(dest => dest.nameplate_color, opt => opt.MapFrom(src => JsonConvert.SerializeObject(src.NameplateColor)))
            .ForMember(dest => dest.nameplate_use_color, opt => opt.MapFrom(src => JsonConvert.SerializeObject(src.NameplateUseColor)));

        this.CreateMap<PlayerConfigDTO, PlayerConfig>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
            .ForMember(dest => dest.Created, opt => opt.MapFrom(src => src.created))
            .ForMember(dest => dest.Updated, opt => opt.MapFrom(src => src.updated))
            .ForMember(dest => dest.PlayerConfigType, opt => opt.MapFrom(src => src.player_config_type))
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
            .ForMember(dest => dest.PlayerId, opt => opt.MapFrom(src => src.player_id))
            .ForMember(dest => dest.CategoryId, opt => opt.MapFrom(src => src.category_id))
            .ForMember(dest => dest.PlayerListNameColor, opt => opt.MapFrom(src => JsonConvert.DeserializeObject<ConfigValue<uint>>(src.player_list_name_color)))
            .ForMember(dest => dest.ListIcons, opt => opt.MapFrom(src => ReadListIcons(src.player_list_icons, src.player_config_type)))
            .ForMember(dest => dest.NameplateMark, opt => opt.MapFrom(src => ReadValue(src.nameplate_mark, src.player_config_type, c => c.NameplateMark)))
            .ForMember(dest => dest.NameplateMarkPlacement, opt => opt.MapFrom(src => ReadValue(src.nameplate_mark_placement, src.player_config_type, c => c.NameplateMarkPlacement)))
            .ForMember(dest => dest.NameplateColor, opt => opt.MapFrom(src => JsonConvert.DeserializeObject<ConfigValue<uint>>(src.nameplate_color)))
            .ForMember(dest => dest.NameplateUseColor, opt => opt.MapFrom(src => JsonConvert.DeserializeObject<ConfigValue<bool>>(src.nameplate_use_color)));
    }

    #endregion

    #region Methods

    private static ConfigValue<ListIconSlot>[] ReadListIcons(string? json, PlayerConfigType config_type)
    {
        var stored = string.IsNullOrWhiteSpace(json) ? null : TryDeserialize<ConfigValue<ListIconSlot>[]>(json);
        if (stored?.Length == PlayerConfig.ListIconSlotCount)
        {
            return stored;
        }

        var inheritOverride = config_type == PlayerConfigType.Default ? InheritOverride.None : InheritOverride.Inherit;
        return PlayerConfig.CreateListIcons(inheritOverride);
    }

    private static ConfigValue<T> ReadValue<T>(string? json, PlayerConfigType config_type, Func<PlayerConfig, ConfigValue<T>> fallback)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return fallback(new PlayerConfig(config_type));
        }

        try
        {
            return JsonConvert.DeserializeObject<ConfigValue<T>>(json);
        }
        catch (JsonException)
        {
            return fallback(new PlayerConfig(config_type));
        }
    }

    private static T? TryDeserialize<T>(string json) where T : class
    {
        try
        {
            return JsonConvert.DeserializeObject<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    #endregion
}
