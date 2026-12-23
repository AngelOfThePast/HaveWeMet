using AutoMapper;

namespace HaveWeMet;

public class EncounterMappingProfile : Profile
{
    #region Constructors

    public EncounterMappingProfile()
    {
        this.CreateMap<Encounter, EncounterDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.territory_type_id, o => o.MapFrom(s => s.TerritoryTypeId))
            .ForMember(d => d.ended, o => o.MapFrom(s => s.Ended))
            .ForMember(d => d.cleared, o => o.MapFrom(s => s.Cleared ? 1 : 0))
            .ForMember(d => d.your_jobs, o => o.MapFrom(s => IdListFormat.Join(s.YourJobIds)))
            .ForMember(d => d.your_job_pairs, o => o.MapFrom(s => JobPairFormat.Join(s.YourJobPairs)))
            .ForMember(d => d.wipes, o => o.MapFrom(s => s.Wipes))
            .ForMember(d => d.your_deaths, o => o.MapFrom(s => s.YourDeaths))
            .ForMember(d => d.your_content_id, o => o.MapFrom(s => (long?)s.YourContentId))
            .ForMember(d => d.misc_int_1, o => o.MapFrom(s => s.MiscInt1))
            .ForMember(d => d.misc_int_2, o => o.MapFrom(s => s.MiscInt2))
            .ForMember(d => d.misc_int_3, o => o.MapFrom(s => s.MiscInt3))
            .ForMember(d => d.misc_int_4, o => o.MapFrom(s => s.MiscInt4))
            .ForMember(d => d.misc_int_5, o => o.MapFrom(s => s.MiscInt5))
            .ForMember(d => d.misc_int_6, o => o.MapFrom(s => s.MiscInt6))
            .ForMember(d => d.misc_int_7, o => o.MapFrom(s => s.MiscInt7))
            .ForMember(d => d.ranked, o => o.MapFrom(s => s.IsRanked ? 1 : 0))
            .ForMember(d => d.hunt_train, o => o.MapFrom(s => s.IsHuntTrain ? 1 : 0))
            .ForMember(d => d.hunt_label, o => o.MapFrom(s => s.HuntLabel))
            .ForMember(d => d.fate_farm, o => o.MapFrom(s => s.IsFateFarm ? 1 : 0))
            .ForMember(d => d.zone_visit, o => o.MapFrom(s => s.IsZoneVisit ? 1 : 0))
            .ForMember(d => d.interaction, o => o.MapFrom(s => s.IsInteraction ? 1 : 0))
            .ForMember(d => d.ward, o => o.MapFrom(s => s.Ward))
            .ForMember(d => d.world_id, o => o.MapFrom(s => (int?)s.WorldId))
            .ForMember(d => d.session_started, o => o.MapFrom(s => s.SessionStarted))
            .ForMember(d => d.party_finder_message, o => o.MapFrom(s => s.PartyFinderMessage))
            .ForMember(d => d.party_finder_objective, o => o.MapFrom(s => s.PartyFinderObjective))
            .ForMember(d => d.party_finder_tags, o => o.MapFrom(s => s.PartyFinderTags))
            .ForMember(d => d.party_finder_listing_id, o => o.MapFrom(s => s.PartyFinderListingId))
            .ForMember(d => d.roulette_id, o => o.MapFrom(s => (int?)s.RouletteId));

        this.CreateMap<EncounterDTO, Encounter>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.TerritoryTypeId, o => o.MapFrom(s => s.territory_type_id))
            .ForMember(d => d.Ended, o => o.MapFrom(s => s.ended))
            .ForMember(d => d.Cleared, o => o.MapFrom(s => s.cleared != 0))
            .ForMember(d => d.YourJobIds, o => o.MapFrom(s => IdListFormat.Parse(s.your_jobs)))
            .ForMember(d => d.YourJobPairs, o => o.MapFrom(s => JobPairFormat.Parse(s.your_job_pairs)))
            .ForMember(d => d.Wipes, o => o.MapFrom(s => s.wipes))
            .ForMember(d => d.YourDeaths, o => o.MapFrom(s => s.your_deaths))
            .ForMember(d => d.YourContentId, o => o.MapFrom(s => (ulong?)s.your_content_id))
            .ForMember(d => d.MiscInt1, o => o.MapFrom(s => s.misc_int_1))
            .ForMember(d => d.MiscInt2, o => o.MapFrom(s => s.misc_int_2))
            .ForMember(d => d.MiscInt3, o => o.MapFrom(s => s.misc_int_3))
            .ForMember(d => d.MiscInt4, o => o.MapFrom(s => s.misc_int_4))
            .ForMember(d => d.MiscInt5, o => o.MapFrom(s => s.misc_int_5))
            .ForMember(d => d.MiscInt6, o => o.MapFrom(s => s.misc_int_6))
            .ForMember(d => d.MiscInt7, o => o.MapFrom(s => s.misc_int_7))
            .ForMember(d => d.IsRanked, o => o.MapFrom(s => s.ranked != 0))
            .ForMember(d => d.IsHuntTrain, o => o.MapFrom(s => s.hunt_train != 0))
            .ForMember(d => d.HuntLabel, o => o.MapFrom(s => s.hunt_label))
            .ForMember(d => d.IsFateFarm, o => o.MapFrom(s => s.fate_farm != 0))
            .ForMember(d => d.IsZoneVisit, o => o.MapFrom(s => s.zone_visit != 0))
            .ForMember(d => d.IsInteraction, o => o.MapFrom(s => s.interaction != 0))
            .ForMember(d => d.Ward, o => o.MapFrom(s => s.ward))
            .ForMember(d => d.WorldId, o => o.MapFrom(s => (uint?)s.world_id))
            .ForMember(d => d.SessionStarted, o => o.MapFrom(s => s.session_started))
            .ForMember(d => d.PartyFinderMessage, o => o.MapFrom(s => s.party_finder_message))
            .ForMember(d => d.PartyFinderObjective, o => o.MapFrom(s => s.party_finder_objective))
            .ForMember(d => d.PartyFinderTags, o => o.MapFrom(s => s.party_finder_tags))
            .ForMember(d => d.PartyFinderListingId, o => o.MapFrom(s => s.party_finder_listing_id))
            .ForMember(d => d.RouletteId, o => o.MapFrom(s => (uint?)s.roulette_id));
    }

    #endregion
}
