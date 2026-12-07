using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class EncounterMappingProfile : Profile
{
    private const char JobSeparator = ',';

    public EncounterMappingProfile()
    {
        CreateMap<Encounter, EncounterDTO>()
            .ForMember(dest => dest.id, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.created, opt => opt.MapFrom(src => src.Created))
            .ForMember(dest => dest.updated, opt => opt.MapFrom(src => src.Updated))
            .ForMember(dest => dest.territory_type_id, opt => opt.MapFrom(src => src.TerritoryTypeId))
            .ForMember(dest => dest.ended, opt => opt.MapFrom(src => src.Ended))
            .ForMember(dest => dest.cleared, opt => opt.MapFrom(src => src.Cleared ? 1 : 0))
            .ForMember(dest => dest.your_jobs, opt => opt.MapFrom(src => string.Join(JobSeparator, src.YourJobIds)))
            .ForMember(dest => dest.wipes, opt => opt.MapFrom(src => src.Wipes))
            .ForMember(dest => dest.your_deaths, opt => opt.MapFrom(src => src.YourDeaths))
            .ForMember(dest => dest.your_content_id, opt => opt.MapFrom(src => (long?)src.YourContentId));

        CreateMap<EncounterDTO, Encounter>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
            .ForMember(dest => dest.Created, opt => opt.MapFrom(src => src.created))
            .ForMember(dest => dest.Updated, opt => opt.MapFrom(src => src.updated))
            .ForMember(dest => dest.TerritoryTypeId, opt => opt.MapFrom(src => src.territory_type_id))
            .ForMember(dest => dest.Ended, opt => opt.MapFrom(src => src.ended))
            .ForMember(dest => dest.Cleared, opt => opt.MapFrom(src => src.cleared != 0))
            .ForMember(dest => dest.YourJobIds, opt => opt.MapFrom(src => ParseJobIds(src.your_jobs)))
            .ForMember(dest => dest.Wipes, opt => opt.MapFrom(src => src.wipes))
            .ForMember(dest => dest.YourDeaths, opt => opt.MapFrom(src => src.your_deaths))
            .ForMember(dest => dest.YourContentId, opt => opt.MapFrom(src => (ulong?)src.your_content_id));
    }

    private static List<uint> ParseJobIds(string jobIds) =>
        jobIds.Split(JobSeparator, StringSplitOptions.RemoveEmptyEntries).Select(uint.Parse).ToList();
}
