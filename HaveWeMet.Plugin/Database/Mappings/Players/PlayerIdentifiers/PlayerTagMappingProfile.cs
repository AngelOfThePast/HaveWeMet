using AutoMapper;

namespace HaveWeMet;

public class PlayerTagMappingProfile : Profile
{
    #region Constructors

    public PlayerTagMappingProfile()
    {
        this.CreateMap<PlayerTag, PlayerTagDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.player_id, o => o.MapFrom(s => s.PlayerId))
            .ForMember(d => d.tag_id, o => o.MapFrom(s => s.TagId));

        this.CreateMap<PlayerTagDTO, PlayerTag>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.PlayerId, o => o.MapFrom(s => s.player_id))
            .ForMember(d => d.TagId, o => o.MapFrom(s => s.tag_id));
    }

    #endregion
}
