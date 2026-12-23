using System.Collections.Generic;
using AutoMapper;

namespace HaveWeMet;

public class PlayerMappingProfile : Profile
{
    #region Constructors

    public PlayerMappingProfile()
    {
        this.CreateMap<Player, PlayerDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.first_seen, o => o.MapFrom(s => s.FirstSeen))
            .ForMember(d => d.last_seen, o => o.MapFrom(s => s.LastSeen))
            .ForMember(d => d.customize, o => o.MapFrom(s => s.Customize))
            .ForMember(d => d.seen_count, o => o.MapFrom(s => s.SeenCount))
            .ForMember(d => d.overworld_seen_count, o => o.MapFrom(s => s.OverworldSeenCount))
            .ForMember(d => d.free_company_state, o => o.MapFrom(s => (int)s.FreeCompany.Key))
            .ForMember(d => d.free_company_tag, o => o.MapFrom(s => s.FreeCompany.Value))
            .ForMember(d => d.key, o => o.MapFrom(s => s.Key))
            .ForMember(d => d.name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.notes, o => o.MapFrom(s => s.Notes))
            .ForMember(d => d.entity_id, o => o.MapFrom(s => s.EntityId))
            .ForMember(d => d.world_id, o => o.MapFrom(s => s.WorldId))
            .ForMember(d => d.last_territory_type, o => o.MapFrom(s => s.LastTerritoryType))
            .ForMember(d => d.content_id, o => o.MapFrom(s => s.ContentId));

        this.CreateMap<PlayerDTO, Player>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.FirstSeen, o => o.MapFrom(s => s.first_seen))
            .ForMember(d => d.LastSeen, o => o.MapFrom(s => s.last_seen))
            .ForMember(d => d.Customize, o => o.MapFrom(s => s.customize))
            .ForMember(d => d.SeenCount, o => o.MapFrom(s => s.seen_count))
            .ForMember(d => d.OverworldSeenCount, o => o.MapFrom(s => s.overworld_seen_count))
            .ForMember(d => d.FreeCompany, o => o.MapFrom(s => new KeyValuePair<FreeCompanyState, string>(s.free_company_state, s.free_company_tag)))
            .ForMember(d => d.Key, o => o.MapFrom(s => s.key))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.name))
            .ForMember(d => d.Notes, o => o.MapFrom(s => s.notes))
            .ForMember(d => d.EntityId, o => o.MapFrom(s => s.entity_id))
            .ForMember(d => d.WorldId, o => o.MapFrom(s => s.world_id))
            .ForMember(d => d.LastTerritoryType, o => o.MapFrom(s => s.last_territory_type))
            .ForMember(d => d.ContentId, o => o.MapFrom(s => s.content_id));
    }

    #endregion
}
