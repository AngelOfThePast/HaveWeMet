using AutoMapper;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class EncounterMappingProfile : Profile
{
    public EncounterMappingProfile()
    {
        CreateMap<Encounter, EncounterDTO>()
            .ForMember(dest => dest.id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.created, opt => opt.MapFrom(src => src.Created))
            .ForMember(dest => dest.updated, opt => opt.MapFrom(src => src.Updated))
            .ForMember(dest => dest.territory_type_id, opt => opt.MapFrom(src => src.TerritoryTypeId))
            .ForMember(dest => dest.ended, opt => opt.MapFrom(src => src.Ended))
            .ForMember(dest => dest.cleared, opt => opt.MapFrom(src => src.Cleared ? 1 : 0))
            .ForMember(dest => dest.your_jobs, opt => opt.MapFrom(src => IdListFormat.Join(src.YourJobIds)))
            .ForMember(dest => dest.your_job_pairs, opt => opt.MapFrom(src => JobPairFormat.Join(src.YourJobPairs)))
            .ForMember(dest => dest.wipes, opt => opt.MapFrom(src => src.Wipes))
            .ForMember(dest => dest.your_deaths, opt => opt.MapFrom(src => src.YourDeaths))
            .ForMember(dest => dest.your_content_id, opt => opt.MapFrom(src => (long?)src.YourContentId))
            .ForMember(dest => dest.misc_int_1, opt => opt.MapFrom(src => src.MiscInt1))
            .ForMember(dest => dest.misc_int_2, opt => opt.MapFrom(src => src.MiscInt2))
            .ForMember(dest => dest.misc_int_3, opt => opt.MapFrom(src => src.MiscInt3))
            .ForMember(dest => dest.misc_int_4, opt => opt.MapFrom(src => src.MiscInt4))
            .ForMember(dest => dest.misc_int_5, opt => opt.MapFrom(src => src.MiscInt5))
            .ForMember(dest => dest.misc_int_6, opt => opt.MapFrom(src => src.MiscInt6))
            .ForMember(dest => dest.misc_int_7, opt => opt.MapFrom(src => src.MiscInt7))
            .ForMember(dest => dest.ranked, opt => opt.MapFrom(src => src.IsRanked ? 1 : 0))
            .ForMember(dest => dest.party_finder_message, opt => opt.MapFrom(src => src.PartyFinderMessage))
            .ForMember(dest => dest.party_finder_objective, opt => opt.MapFrom(src => src.PartyFinderObjective))
            .ForMember(dest => dest.party_finder_tags, opt => opt.MapFrom(src => src.PartyFinderTags))
            .ForMember(dest => dest.party_finder_listing_id, opt => opt.MapFrom(src => src.PartyFinderListingId));

        CreateMap<EncounterDTO, Encounter>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
            .ForMember(dest => dest.Created, opt => opt.MapFrom(src => src.created))
            .ForMember(dest => dest.Updated, opt => opt.MapFrom(src => src.updated))
            .ForMember(dest => dest.TerritoryTypeId, opt => opt.MapFrom(src => src.territory_type_id))
            .ForMember(dest => dest.Ended, opt => opt.MapFrom(src => src.ended))
            .ForMember(dest => dest.Cleared, opt => opt.MapFrom(src => src.cleared != 0))
            .ForMember(dest => dest.YourJobIds, opt => opt.MapFrom(src => IdListFormat.Parse(src.your_jobs)))
            .ForMember(dest => dest.YourJobPairs, opt => opt.MapFrom(src => JobPairFormat.Parse(src.your_job_pairs)))
            .ForMember(dest => dest.Wipes, opt => opt.MapFrom(src => src.wipes))
            .ForMember(dest => dest.YourDeaths, opt => opt.MapFrom(src => src.your_deaths))
            .ForMember(dest => dest.YourContentId, opt => opt.MapFrom(src => (ulong?)src.your_content_id))
            .ForMember(dest => dest.MiscInt1, opt => opt.MapFrom(src => src.misc_int_1))
            .ForMember(dest => dest.MiscInt2, opt => opt.MapFrom(src => src.misc_int_2))
            .ForMember(dest => dest.MiscInt3, opt => opt.MapFrom(src => src.misc_int_3))
            .ForMember(dest => dest.MiscInt4, opt => opt.MapFrom(src => src.misc_int_4))
            .ForMember(dest => dest.MiscInt5, opt => opt.MapFrom(src => src.misc_int_5))
            .ForMember(dest => dest.MiscInt6, opt => opt.MapFrom(src => src.misc_int_6))
            .ForMember(dest => dest.MiscInt7, opt => opt.MapFrom(src => src.misc_int_7))
            .ForMember(dest => dest.IsRanked, opt => opt.MapFrom(src => src.ranked != 0))
            .ForMember(dest => dest.PartyFinderMessage, opt => opt.MapFrom(src => src.party_finder_message))
            .ForMember(dest => dest.PartyFinderObjective, opt => opt.MapFrom(src => src.party_finder_objective))
            .ForMember(dest => dest.PartyFinderTags, opt => opt.MapFrom(src => src.party_finder_tags))
            .ForMember(dest => dest.PartyFinderListingId, opt => opt.MapFrom(src => src.party_finder_listing_id));
    }
}
