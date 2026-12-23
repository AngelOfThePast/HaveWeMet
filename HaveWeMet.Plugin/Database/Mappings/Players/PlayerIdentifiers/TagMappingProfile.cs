using AutoMapper;

namespace HaveWeMet;

public class TagMappingProfile : Profile
{
    #region Constructors

    public TagMappingProfile()
    {
        this.CreateMap<Tag, TagDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.color, o => o.MapFrom(s => s.Color))
            .ForMember(d => d.description, o => o.MapFrom(s => s.Description))
            .ForMember(d => d.icon_type, o => o.MapFrom(s => (int)s.IconType))
            .ForMember(d => d.icon_id, o => o.MapFrom(s => (long)s.IconId))
            .ForMember(d => d.type, o => o.MapFrom(s => (int)s.Type))
            .ForMember(d => d.game_id, o => o.MapFrom(s => (long)s.GameId))
            .ForMember(d => d.is_hidden, o => o.MapFrom(s => s.IsHidden))
            .ForMember(d => d.is_default, o => o.MapFrom(s => s.IsDefault));

        this.CreateMap<TagDTO, Tag>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.name))
            .ForMember(d => d.Color, o => o.MapFrom(s => s.color))
            .ForMember(d => d.Description, o => o.MapFrom(s => s.description))
            .ForMember(d => d.IconType, o => o.MapFrom(s => (TagIconType)s.icon_type))
            .ForMember(d => d.IconId, o => o.MapFrom(s => (uint)s.icon_id))
            .ForMember(d => d.Type, o => o.MapFrom(s => (TagType)s.type))
            .ForMember(d => d.GameId, o => o.MapFrom(s => (uint)s.game_id))
            .ForMember(d => d.IsHidden, o => o.MapFrom(s => s.is_hidden))
            .ForMember(d => d.IsDefault, o => o.MapFrom(s => s.is_default));
    }

    #endregion
}
