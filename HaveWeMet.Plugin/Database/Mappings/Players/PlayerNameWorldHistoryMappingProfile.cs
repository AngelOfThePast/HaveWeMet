using AutoMapper;

namespace HaveWeMet;

public class PlayerNameWorldHistoryMappingProfile : Profile
{
    #region Constructors

    public PlayerNameWorldHistoryMappingProfile()
    {
        this.CreateMap<PlayerNameWorldHistory, PlayerNameWorldHistoryDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.is_migrated, o => o.MapFrom(s => s.IsMigrated))
            .ForMember(d => d.source, o => o.MapFrom(s => s.Source))
            .ForMember(d => d.player_name, o => o.MapFrom(s => s.PlayerName))
            .ForMember(d => d.world_id, o => o.MapFrom(s => s.WorldId))
            .ForMember(d => d.player_id, o => o.MapFrom(s => s.PlayerId));

        this.CreateMap<PlayerNameWorldHistoryDTO, PlayerNameWorldHistory>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.IsMigrated, o => o.MapFrom(s => s.is_migrated))
            .ForMember(d => d.Source, o => o.MapFrom(s => s.source))
            .ForMember(d => d.PlayerName, o => o.MapFrom(s => s.player_name))
            .ForMember(d => d.WorldId, o => o.MapFrom(s => s.world_id))
            .ForMember(d => d.PlayerId, o => o.MapFrom(s => s.player_id));
    }

    #endregion
}
