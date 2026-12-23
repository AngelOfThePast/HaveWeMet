using AutoMapper;

namespace HaveWeMet;

public class GroupMappingProfile : Profile
{
    #region Constructors

    public GroupMappingProfile()
    {
        this.CreateMap<Group, GroupDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.rank, o => o.MapFrom(s => s.Rank))
            .ForMember(d => d.social_list_id, o => o.MapFrom(s => s.SocialListId))
            .ForMember(d => d.has_settings, o => o.MapFrom(s => s.HasSettings));

        this.CreateMap<GroupDTO, Group>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.name))
            .ForMember(d => d.Rank, o => o.MapFrom(s => s.rank))
            .ForMember(d => d.SocialListId, o => o.MapFrom(s => s.social_list_id))
            .ForMember(d => d.HasSettings, o => o.MapFrom(s => s.has_settings));
    }

    #endregion
}
