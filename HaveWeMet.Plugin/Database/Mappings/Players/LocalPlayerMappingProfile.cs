using AutoMapper;

namespace HaveWeMet;

public class LocalPlayerMappingProfile : Profile
{
    #region Constructors

    public LocalPlayerMappingProfile()
    {
        this.CreateMap<LocalPlayer, LocalPlayerDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.content_id, o => o.MapFrom(s => s.ContentId))
            .ForMember(d => d.name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.world_id, o => o.MapFrom(s => s.WorldId))
            .ForMember(d => d.key, o => o.MapFrom(s => s.Key))
            .ForMember(d => d.customize, o => o.MapFrom(s => s.Customize));

        this.CreateMap<LocalPlayerDTO, LocalPlayer>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.ContentId, o => o.MapFrom(s => s.content_id))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.name))
            .ForMember(d => d.WorldId, o => o.MapFrom(s => s.world_id))
            .ForMember(d => d.Key, o => o.MapFrom(s => s.key))
            .ForMember(d => d.Customize, o => o.MapFrom(s => s.customize));
    }

    #endregion
}
