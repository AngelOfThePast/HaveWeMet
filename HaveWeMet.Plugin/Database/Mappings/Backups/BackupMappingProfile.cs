using AutoMapper;

namespace HaveWeMet;

public class BackupMappingProfile : Profile
{
    #region Constructors

    public BackupMappingProfile()
    {
        this.CreateMap<Backup, BackupDTO>()
            .ForMember(d => d.id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.created, o => o.MapFrom(s => s.Created))
            .ForMember(d => d.updated, o => o.MapFrom(s => s.Updated))
            .ForMember(d => d.backup_type, o => o.MapFrom(s => (int)s.BackupType))
            .ForMember(d => d.name, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.size, o => o.MapFrom(s => s.Size))
            .ForMember(d => d.is_restorable, o => o.MapFrom(s => s.IsRestorable))
            .ForMember(d => d.is_protected, o => o.MapFrom(s => s.IsProtected))
            .ForMember(d => d.notes, o => o.MapFrom(s => s.Notes));

        this.CreateMap<BackupDTO, Backup>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
            .ForMember(d => d.Created, o => o.MapFrom(s => s.created))
            .ForMember(d => d.Updated, o => o.MapFrom(s => s.updated))
            .ForMember(d => d.BackupType, o => o.MapFrom(s => (BackupType)s.backup_type))
            .ForMember(d => d.Name, o => o.MapFrom(s => s.name))
            .ForMember(d => d.Size, o => o.MapFrom(s => s.size))
            .ForMember(d => d.IsRestorable, o => o.MapFrom(s => s.is_restorable))
            .ForMember(d => d.IsProtected, o => o.MapFrom(s => s.is_protected))
            .ForMember(d => d.Notes, o => o.MapFrom(s => s.notes));
    }

    #endregion
}
