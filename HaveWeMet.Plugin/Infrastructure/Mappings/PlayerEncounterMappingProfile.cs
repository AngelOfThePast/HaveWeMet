using AutoMapper;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class PlayerEncounterMappingProfile : Profile
{
    #region Constructors

    public PlayerEncounterMappingProfile()
    {
        CreateMap<PlayerEncounter, PlayerEncounterDTO>()
            .ForMember(dest => dest.id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.created, opt => opt.MapFrom(src => src.Created))
            .ForMember(dest => dest.updated, opt => opt.MapFrom(src => src.Updated))
            .ForMember(dest => dest.ended, opt => opt.MapFrom(src => src.Ended))
            .ForMember(dest => dest.job_id, opt => opt.MapFrom(src => src.JobId))
            .ForMember(dest => dest.job_lvl, opt => opt.MapFrom(src => src.JobLvl))
            .ForMember(dest => dest.player_id, opt => opt.MapFrom(src => src.PlayerId))
            .ForMember(dest => dest.encounter_id, opt => opt.MapFrom(src => src.EncounterId))
            .ForMember(dest => dest.deaths, opt => opt.MapFrom(src => src.Deaths))
            .ForMember(dest => dest.marker_ids, opt => opt.MapFrom(src => IdListFormat.Join(src.MarkerIds)))
            .ForMember(dest => dest.job_ids, opt => opt.MapFrom(src => IdListFormat.Join(src.JobIds)))
            .ForMember(dest => dest.job_pairs, opt => opt.MapFrom(src => JobPairFormat.Join(src.JobPairs)))
            .ForMember(dest => dest.misc_int_1, opt => opt.MapFrom(src => src.MiscInt1))
            .ForMember(dest => dest.misc_int_2, opt => opt.MapFrom(src => src.MiscInt2))
            .ForMember(dest => dest.misc_int_3, opt => opt.MapFrom(src => src.MiscInt3))
            .ForMember(dest => dest.misc_int_4, opt => opt.MapFrom(src => src.MiscInt4))
            .ForMember(dest => dest.misc_int_5, opt => opt.MapFrom(src => src.MiscInt5))
            .ForMember(dest => dest.misc_int_6, opt => opt.MapFrom(src => src.MiscInt6))
            .ForMember(dest => dest.misc_int_7, opt => opt.MapFrom(src => src.MiscInt7))
            .ForMember(dest => dest.misc_int_8, opt => opt.MapFrom(src => src.MiscInt8))
            .ForMember(dest => dest.misc_int_9, opt => opt.MapFrom(src => src.MiscInt9))
            .ForMember(dest => dest.misc_int_10, opt => opt.MapFrom(src => src.MiscInt10))
            .ForMember(dest => dest.in_party, opt => opt.MapFrom(src => src.InParty ? 1 : 0))
            .ForMember(dest => dest.x, opt => opt.MapFrom(src => src.X))
            .ForMember(dest => dest.z, opt => opt.MapFrom(src => src.Z))
            .ForMember(dest => dest.map_id, opt => opt.MapFrom(src => (int?)src.MapId));

        CreateMap<PlayerEncounterDTO, PlayerEncounter>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
            .ForMember(dest => dest.Created, opt => opt.MapFrom(src => src.created))
            .ForMember(dest => dest.Updated, opt => opt.MapFrom(src => src.updated))
            .ForMember(dest => dest.Ended, opt => opt.MapFrom(src => src.ended))
            .ForMember(dest => dest.JobId, opt => opt.MapFrom(src => src.job_id))
            .ForMember(dest => dest.JobLvl, opt => opt.MapFrom(src => src.job_lvl))
            .ForMember(dest => dest.PlayerId, opt => opt.MapFrom(src => src.player_id))
            .ForMember(dest => dest.EncounterId, opt => opt.MapFrom(src => src.encounter_id))
            .ForMember(dest => dest.Deaths, opt => opt.MapFrom(src => src.deaths))
            .ForMember(dest => dest.MarkerIds, opt => opt.MapFrom(src => IdListFormat.Parse(src.marker_ids)))
            .ForMember(dest => dest.JobIds, opt => opt.MapFrom(src => IdListFormat.Parse(src.job_ids)))
            .ForMember(dest => dest.JobPairs, opt => opt.MapFrom(src => JobPairFormat.Parse(src.job_pairs)))
            .ForMember(dest => dest.MiscInt1, opt => opt.MapFrom(src => src.misc_int_1))
            .ForMember(dest => dest.MiscInt2, opt => opt.MapFrom(src => src.misc_int_2))
            .ForMember(dest => dest.MiscInt3, opt => opt.MapFrom(src => src.misc_int_3))
            .ForMember(dest => dest.MiscInt4, opt => opt.MapFrom(src => src.misc_int_4))
            .ForMember(dest => dest.MiscInt5, opt => opt.MapFrom(src => src.misc_int_5))
            .ForMember(dest => dest.MiscInt6, opt => opt.MapFrom(src => src.misc_int_6))
            .ForMember(dest => dest.MiscInt7, opt => opt.MapFrom(src => src.misc_int_7))
            .ForMember(dest => dest.MiscInt8, opt => opt.MapFrom(src => src.misc_int_8))
            .ForMember(dest => dest.MiscInt9, opt => opt.MapFrom(src => src.misc_int_9))
            .ForMember(dest => dest.MiscInt10, opt => opt.MapFrom(src => src.misc_int_10))
            .ForMember(dest => dest.InParty, opt => opt.MapFrom(src => src.in_party != 0))
            .ForMember(dest => dest.X, opt => opt.MapFrom(src => src.x))
            .ForMember(dest => dest.Z, opt => opt.MapFrom(src => src.z))
            .ForMember(dest => dest.MapId, opt => opt.MapFrom(src => (uint?)src.map_id));
    }

    #endregion
}
