using Microsoft.AspNetCore.Http;

namespace VentanillaUnica.Application.DTOs;

public class CrearRadicadoEntranteDto
{
    public string Asunto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string MedioRecepcion { get; set; } = string.Empty;
    public long RemitenteId { get; set; }
    public int DependenciaAsignadaId { get; set; }
    public IFormFile Archivo { get; set; } = null!;
    public string UsuarioId { get; set; } = string.Empty;
}

public class RadicadoEntranteDto
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public DateTime FechaRecepcion { get; set; }
    public string Asunto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string MedioRecepcion { get; set; } = string.Empty;
    public string EstadoGestion { get; set; } = string.Empty;
    public string NombreRemitente { get; set; } = string.Empty;
    public string NombreDependencia { get; set; } = string.Empty;
}

public class RemitenteDto
{
    public long? Id { get; set; }
    public string NumeroDocumento { get; set; } = string.Empty;
    public string TipoDocumento { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
}
