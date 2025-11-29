using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VentanillaUnica.Domain.Entities;

public class Dependencia
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public ICollection<ApplicationUser> Usuarios { get; set; } = new List<ApplicationUser>();
    public ICollection<RadicadoEntrante> RadicadosAsignados { get; set; } = new List<RadicadoEntrante>();
}

public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public int DependenciaId { get; set; }
    public Dependencia Dependencia { get; set; } = null!;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}

// 2. TERCEROS (NORMALIZADO)
public class Remitente
{
    public long Id { get; set; }
    public string NumeroDocumento { get; set; } = string.Empty; // Indexado UNIQUE
    public string TipoDocumento { get; set; } = string.Empty; // CC, NIT, CE
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public ICollection<RadicadoEntrante> Radicados { get; set; } = new List<RadicadoEntrante>();
}

// 3. RADICACIÓN ENTRANTE
public class RadicadoEntrante
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty; // ENTRADA-2024001234
    public DateTime FechaRecepcion { get; set; }
    public string Asunto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string MedioRecepcion { get; set; } = string.Empty; // Físico, Email, Web

    // Relaciones
    public long RemitenteId { get; set; }
    public Remitente Remitente { get; set; } = null!;

    public int DependenciaAsignadaId { get; set; }
    public Dependencia DependenciaAsignada { get; set; } = null!;

    public string EstadoGestion { get; set; } = string.Empty; // Pendiente, EnProceso, Resuelto
    public DateTime? FechaVencimiento { get; set; }

    // Archivos
    public string RutaArchivo { get; set; } = string.Empty;
    public string NombreArchivo { get; set; } = string.Empty;
    public string HashArchivo { get; set; } = string.Empty; // SHA256

    // Auditoría
    public string UsuarioCreacionId { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

// 4. RADICACIÓN SALIENTE
public class RadicadoSaliente
{
    public long Id { get; set; }
    public string Codigo { get; set; } = string.Empty; // SALIDA-2024001234
    public DateTime FechaCreacion { get; set; }
    public string Asunto { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty; // HTML de TinyMCE

    // Relaciones
    public long? DestinatarioId { get; set; }
    public Remitente? Destinatario { get; set; }

    public int DependenciaOrigenId { get; set; }
    public Dependencia DependenciaOrigen { get; set; } = null!;

    // Flujo de estados
    public string Estado { get; set; } = string.Empty; // Borrador, Revisión, Aprobado, Firmado
    public string UsuarioCreacionId { get; set; } = string.Empty;
    public string? UsuarioAprobacionId { get; set; }
    public DateTime? FechaAprobacion { get; set; }

    // Firma Digital
    public bool Firmado { get; set; }
    public string? RutaPDFFirmado { get; set; }
    public DateTime? FechaFirma { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

// 5. AUDITORÍA
public class AuditLog
{
    public long Id { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Tabla { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty; // INSERT, UPDATE, DELETE
    public long RegistroId { get; set; }
    public string? JsonAntes { get; set; }
    public string? JsonDespues { get; set; }
    public DateTime Fecha { get; set; }
    public string DireccionIP { get; set; } = string.Empty;
}
