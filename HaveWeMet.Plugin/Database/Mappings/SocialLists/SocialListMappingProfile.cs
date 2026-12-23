using System.Collections.Generic;
using AutoMapper;
using Newtonsoft.Json;

namespace HaveWeMet;

public class SocialListMappingProfile : Profile
{
    #region Constructors

    public SocialListMappingProfile()
    {
        this.CreateMap<SocialList, SocialListDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.content_id, o => o.MapFrom(s => s.ContentId))
            .ForMember(d => d.list_type, o => o.MapFrom(s => s.ListType))
            .ForMember(d => d.list_number, o => o.MapFrom(s => s.ListNumber))
            .ForMember(d => d.data_center_id, o => o.MapFrom(s => s.DataCenterId))
            .ForMember(d => d.page_count, o => o.MapFrom(s => s.PageCount))
            .ForMember(d => d.add_players, o => o.MapFrom(s => s.AddPlayers))
            .ForMember(d => d.sync_with_category, o => o.MapFrom(s => s.SyncWithGroup))
            .ForMember(d => d.page_last_updated, o => o.MapFrom(s => JsonConvert.SerializeObject(s.PageLastUpdated)));

        this.CreateMap<SocialListDTO, SocialList>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.ContentId, o => o.MapFrom(s => s.content_id))
            .ForMember(d => d.ListType, o => o.MapFrom(s => s.list_type))
            .ForMember(d => d.ListNumber, o => o.MapFrom(s => s.list_number))
            .ForMember(d => d.DataCenterId, o => o.MapFrom(s => s.data_center_id))
            .ForMember(d => d.PageCount, o => o.MapFrom(s => s.page_count))
            .ForMember(d => d.AddPlayers, o => o.MapFrom(s => s.add_players))
            .ForMember(d => d.SyncWithGroup, o => o.MapFrom(s => s.sync_with_category))
            .ForMember(d => d.DefaultGroupIds, o => o.Ignore())
            .ForMember(d => d.PageLastUpdated, o => o.MapFrom(s => JsonConvert.DeserializeObject<Dictionary<ushort, long>>(s.page_last_updated)));
    }

    #endregion
}
