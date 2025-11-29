using AutoMapper;
using VentanillaUnica.Application.DTOs;
using VentanillaUnica.Domain.Entities;

namespace VentanillaUnica.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<RadicadoEntrante, RadicadoEntranteDto>()
            .ForMember(d => d.NombreRemitente, o => o.MapFrom(s => s.Remitente.Nombre))
            .ForMember(d => d.NombreDependencia, o => o.MapFrom(s => s.DependenciaAsignada.Nombre));

        CreateMap<Remitente, RemitenteDto>().ReverseMap();
    }
}
