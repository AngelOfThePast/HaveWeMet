using AutoMapper;
using Newtonsoft.Json;

namespace HaveWeMet;

public class PlayerConfigMappingProfile : Profile
{
    #region Constructors

    public PlayerConfigMappingProfile()
    {
        this.CreateMap<PlayerConfig, PlayerConfigDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.player_config_type, o => o.MapFrom(s => s.PlayerConfigType))
            .ForMember(d => d.player_id, o => o.MapFrom(s => s.PlayerId))
            .ForMember(d => d.category_id, o => o.MapFrom(s => s.GroupId))
            .ForMember(d => d.player_list_name_color, o => o.MapFrom(s => JsonConvert.SerializeObject(s.PlayerListNameColor)))
            .ForMember(d => d.player_list_icons, o => o.MapFrom(s => JsonConvert.SerializeObject(s.ListIcons)));

        this.CreateMap<PlayerConfigDTO, PlayerConfig>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.PlayerConfigType, o => o.MapFrom(s => s.player_config_type))
            .ForMember(d => d.PlayerId, o => o.MapFrom(s => s.player_id))
            .ForMember(d => d.GroupId, o => o.MapFrom(s => s.category_id))
            .ForMember(d => d.PlayerListNameColor, o => o.MapFrom(s => JsonConvert.DeserializeObject<InheritableSetting<uint>>(s.player_list_name_color)))
            .ForMember(d => d.ListIcons, o => o.MapFrom(s => ReadListIcons(s.player_list_icons, s.player_config_type)));
    }

    #endregion

    #region Answers

    private static InheritableSetting<ListIconSlot>[] ReadListIcons(string? json, PlayerConfigType config_type)
    {
        var stored = string.IsNullOrWhiteSpace(json) ? null : TryDeserialize<InheritableSetting<ListIconSlot>[]>(json);
        if (stored?.Length == PlayerConfig.ListIconSlotCount)
        {
            return stored;
        }

        var inheritOverride = config_type == PlayerConfigType.Default ? InheritOverride.None : InheritOverride.Inherit;
        return PlayerConfig.CreateListIcons(inheritOverride);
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
