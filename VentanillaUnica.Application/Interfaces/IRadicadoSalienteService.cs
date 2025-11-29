using VentanillaUnica.Application.DTOs;

namespace VentanillaUnica.Application.Interfaces;

public interface IRadicadoSalienteService
{
    Task<RadicadoSalienteDto> CrearBorradorAsync(CrearRadicadoSalienteDto dto);
    Task<RadicadoSalienteDto> TransicionarEstadoAsync(long id, string nuevoEstado, string usuarioId, string rol);
    Task<RadicadoSalienteDto> ObtenerPorIdAsync(long id);
}

public class RadicadoSalienteDto
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public string Asunto { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string NombreDestinatario { get; set; } = string.Empty;
}

public class CrearRadicadoSalienteDto
{
    public string Asunto { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public long DestinatarioId { get; set; }
    public int DependenciaOrigenId { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
}
