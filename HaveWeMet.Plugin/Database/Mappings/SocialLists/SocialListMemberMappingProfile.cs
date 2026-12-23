using AutoMapper;

namespace HaveWeMet;

public class SocialListMemberMappingProfile : Profile
{
    #region Constructors

    public SocialListMemberMappingProfile()
    {
        this.CreateMap<SocialListMember, SocialListMemberDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.content_id, o => o.MapFrom(s => s.ContentId))
            .ForMember(d => d.key, o => o.MapFrom(s => s.Key))
            .ForMember(d => d.name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.world_id, o => o.MapFrom(s => s.WorldId))
            .ForMember(d => d.page_number, o => o.MapFrom(s => s.PageNumber))
            .ForMember(d => d.social_list_id, o => o.MapFrom(s => s.SocialListId));

        this.CreateMap<SocialListMemberDTO, SocialListMember>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.ContentId, o => o.MapFrom(s => s.content_id))
            .ForMember(d => d.Key, o => o.MapFrom(s => s.key))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.name))
            .ForMember(d => d.WorldId, o => o.MapFrom(s => s.world_id))
            .ForMember(d => d.PageNumber, o => o.MapFrom(s => s.page_number))
            .ForMember(d => d.SocialListId, o => o.MapFrom(s => s.social_list_id));
    }

    #endregion
}
