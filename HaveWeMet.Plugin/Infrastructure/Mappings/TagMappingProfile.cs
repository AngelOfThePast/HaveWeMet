using AutoMapper;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class TagMappingProfile : Profile
{
    #region Constructors

    public TagMappingProfile()
    {
        CreateMap<Tag, TagDTO>()
            .ForMember(dest => dest.id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.created, opt => opt.MapFrom(src => src.Created))
            .ForMember(dest => dest.updated, opt => opt.MapFrom(src => src.Updated))
            .ForMember(dest => dest.name, opt => opt.MapFrom(src => src.Name))
            .ForMember(dest => dest.color, opt => opt.MapFrom(src => src.Color))
            .ForMember(dest => dest.description, opt => opt.MapFrom(src => src.Description))
            .ForMember(dest => dest.icon_type, opt => opt.MapFrom(src => (int)src.IconType))
            .ForMember(dest => dest.icon_id, opt => opt.MapFrom(src => (long)src.IconId))
            .ForMember(dest => dest.type, opt => opt.MapFrom(src => (int)src.Type))
            .ForMember(dest => dest.game_id, opt => opt.MapFrom(src => (long)src.GameId))
            .ForMember(dest => dest.is_hidden, opt => opt.MapFrom(src => src.IsHidden))
            .ForMember(dest => dest.is_default, opt => opt.MapFrom(src => src.IsDefault));

        CreateMap<TagDTO, Tag>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
            .ForMember(dest => dest.Created, opt => opt.MapFrom(src => src.created))
            .ForMember(dest => dest.Updated, opt => opt.MapFrom(src => src.updated))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.name))
            .ForMember(dest => dest.Color, opt => opt.MapFrom(src => src.color))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.description))
            .ForMember(dest => dest.IconType, opt => opt.MapFrom(src => (TagIconType)src.icon_type))
            .ForMember(dest => dest.IconId, opt => opt.MapFrom(src => (uint)src.icon_id))
            .ForMember(dest => dest.Type, opt => opt.MapFrom(src => (TagType)src.type))
            .ForMember(dest => dest.GameId, opt => opt.MapFrom(src => (uint)src.game_id))
            .ForMember(dest => dest.IsHidden, opt => opt.MapFrom(src => src.is_hidden))
            .ForMember(dest => dest.IsDefault, opt => opt.MapFrom(src => src.is_default));
    }

    #endregion
}
