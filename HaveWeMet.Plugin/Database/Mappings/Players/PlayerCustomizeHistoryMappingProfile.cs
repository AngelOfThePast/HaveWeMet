using AutoMapper;

namespace HaveWeMet;

public class PlayerCustomizeHistoryMappingProfile : Profile
{
    #region Constructors

    public PlayerCustomizeHistoryMappingProfile()
    {
        this.CreateMap<PlayerCustomizeHistory, PlayerCustomizeHistoryDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.is_migrated, o => o.MapFrom(s => s.IsMigrated))
            .ForMember(d => d.player_id, o => o.MapFrom(s => s.PlayerId))
            .ForMember(d => d.customize, o => o.MapFrom(s => s.Customize));

        this.CreateMap<PlayerCustomizeHistoryDTO, PlayerCustomizeHistory>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.IsMigrated, o => o.MapFrom(s => s.is_migrated))
            .ForMember(d => d.PlayerId, o => o.MapFrom(s => s.player_id))
            .ForMember(d => d.Customize, o => o.MapFrom(s => s.customize));
    }

    #endregion
}
