using AutoMapper;

namespace HaveWeMet;

public class PlayerEncounterMappingProfile : Profile
{
    #region Constructors

    public PlayerEncounterMappingProfile()
    {
        this.CreateMap<PlayerEncounter, PlayerEncounterDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.ended, o => o.MapFrom(s => s.Ended))
            .ForMember(d => d.job_id, o => o.MapFrom(s => s.JobId))
            .ForMember(d => d.job_lvl, o => o.MapFrom(s => s.JobLvl))
            .ForMember(d => d.player_id, o => o.MapFrom(s => s.PlayerId))
            .ForMember(d => d.encounter_id, o => o.MapFrom(s => s.EncounterId))
            .ForMember(d => d.deaths, o => o.MapFrom(s => s.Deaths))
            .ForMember(d => d.marker_ids, o => o.MapFrom(s => IdListFormat.Join(s.MarkerIds)))
            .ForMember(d => d.job_ids, o => o.MapFrom(s => IdListFormat.Join(s.JobIds)))
            .ForMember(d => d.job_pairs, o => o.MapFrom(s => JobPairFormat.Join(s.JobPairs)))
            .ForMember(d => d.misc_int_1, o => o.MapFrom(s => s.MiscInt1))
            .ForMember(d => d.misc_int_2, o => o.MapFrom(s => s.MiscInt2))
            .ForMember(d => d.misc_int_3, o => o.MapFrom(s => s.MiscInt3))
            .ForMember(d => d.misc_int_4, o => o.MapFrom(s => s.MiscInt4))
            .ForMember(d => d.misc_int_5, o => o.MapFrom(s => s.MiscInt5))
            .ForMember(d => d.misc_int_6, o => o.MapFrom(s => s.MiscInt6))
            .ForMember(d => d.misc_int_7, o => o.MapFrom(s => s.MiscInt7))
            .ForMember(d => d.misc_int_8, o => o.MapFrom(s => s.MiscInt8))
            .ForMember(d => d.misc_int_9, o => o.MapFrom(s => s.MiscInt9))
            .ForMember(d => d.misc_int_10, o => o.MapFrom(s => s.MiscInt10))
            .ForMember(d => d.in_party, o => o.MapFrom(s => s.InParty ? 1 : 0))
            .ForMember(d => d.x, o => o.MapFrom(s => s.X))
            .ForMember(d => d.z, o => o.MapFrom(s => s.Z))
            .ForMember(d => d.map_id, o => o.MapFrom(s => (int?)s.MapId));

        this.CreateMap<PlayerEncounterDTO, PlayerEncounter>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.Ended, o => o.MapFrom(s => s.ended))
            .ForMember(d => d.JobId, o => o.MapFrom(s => s.job_id))
            .ForMember(d => d.JobLvl, o => o.MapFrom(s => s.job_lvl))
            .ForMember(d => d.PlayerId, o => o.MapFrom(s => s.player_id))
            .ForMember(d => d.EncounterId, o => o.MapFrom(s => s.encounter_id))
            .ForMember(d => d.Deaths, o => o.MapFrom(s => s.deaths))
            .ForMember(d => d.MarkerIds, o => o.MapFrom(s => IdListFormat.Parse(s.marker_ids)))
            .ForMember(d => d.JobIds, o => o.MapFrom(s => IdListFormat.Parse(s.job_ids)))
            .ForMember(d => d.JobPairs, o => o.MapFrom(s => JobPairFormat.Parse(s.job_pairs)))
            .ForMember(d => d.MiscInt1, o => o.MapFrom(s => s.misc_int_1))
            .ForMember(d => d.MiscInt2, o => o.MapFrom(s => s.misc_int_2))
            .ForMember(d => d.MiscInt3, o => o.MapFrom(s => s.misc_int_3))
            .ForMember(d => d.MiscInt4, o => o.MapFrom(s => s.misc_int_4))
            .ForMember(d => d.MiscInt5, o => o.MapFrom(s => s.misc_int_5))
            .ForMember(d => d.MiscInt6, o => o.MapFrom(s => s.misc_int_6))
            .ForMember(d => d.MiscInt7, o => o.MapFrom(s => s.misc_int_7))
            .ForMember(d => d.MiscInt8, o => o.MapFrom(s => s.misc_int_8))
            .ForMember(d => d.MiscInt9, o => o.MapFrom(s => s.misc_int_9))
            .ForMember(d => d.MiscInt10, o => o.MapFrom(s => s.misc_int_10))
            .ForMember(d => d.InParty, o => o.MapFrom(s => s.in_party != 0))
            .ForMember(d => d.X, o => o.MapFrom(s => s.x))
            .ForMember(d => d.Z, o => o.MapFrom(s => s.z))
            .ForMember(d => d.MapId, o => o.MapFrom(s => (uint?)s.map_id));
    }

    #endregion
}
