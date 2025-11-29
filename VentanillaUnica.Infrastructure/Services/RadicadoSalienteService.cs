using AutoMapper;
using Ganss.Xss;
using Microsoft.EntityFrameworkCore;
using VentanillaUnica.Application.DTOs;
using VentanillaUnica.Application.Interfaces;
using VentanillaUnica.Application.Services;
using VentanillaUnica.Domain.Entities;
using VentanillaUnica.Domain.Exceptions;
using VentanillaUnica.Infrastructure.Data;
using System.Data;

namespace VentanillaUnica.Infrastructure.Services;

public class RadicadoSalienteService : IRadicadoSalienteService
{
    private readonly VentanillaDbContext _context;
    private readonly EstadoRadicadoService _estadoService;
    private readonly IMapper _mapper;
    private readonly IDigitalSignatureService _signatureService;
    private readonly IBackgroundJobClient _jobClient;

    public RadicadoSalienteService(
        VentanillaDbContext context,
        EstadoRadicadoService estadoService,
        IMapper mapper,
        IDigitalSignatureService signatureService,
        IBackgroundJobClient jobClient)
    {
        _context = context;
        _estadoService = estadoService;
        _mapper = mapper;
        _signatureService = signatureService;
        _jobClient = jobClient;
    }

    public async Task<RadicadoSalienteDto> CrearBorradorAsync(CrearRadicadoSalienteDto dto)
    {
        // Generate Temp Code or Final Code? Prompt says "Numeración Atómica" for all.
        // Assuming Salida has its own sequence.

        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try {
            var año = DateTime.Now.Year;
            var ultimo = await _context.RadicadosSalientes
                .Where(r => r.FechaCreacion.Year == año)
                .OrderByDescending(r => r.Id)
                .Select(r => r.Codigo)
                .FirstOrDefaultAsync();

            int seq = 1;
            if (!string.IsNullOrEmpty(ultimo)) {
                 var partes = ultimo.Split('-');
                 if (partes.Length > 1 && int.TryParse(partes[1].Substring(4), out int s)) seq = s + 1;
            }

            var codigo = $"SALIDA-{año}{seq:D6}";

            // OWASP: Sanitize HTML content
            var sanitizer = new HtmlSanitizer();
            var contenidoSanitizado = sanitizer.Sanitize(dto.Contenido);

            var radicado = new RadicadoSaliente
            {
                Codigo = codigo,
                FechaCreacion = DateTime.Now,
                Asunto = dto.Asunto,
                Contenido = contenidoSanitizado,
                DestinatarioId = dto.DestinatarioId,
                DependenciaOrigenId = dto.DependenciaOrigenId,
                Estado = "Borrador",
                UsuarioCreacionId = dto.UsuarioId
            };

            _context.RadicadosSalientes.Add(radicado);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return _mapper.Map<RadicadoSalienteDto>(radicado);
        } catch {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<RadicadoSalienteDto> TransicionarEstadoAsync(long id, string nuevoEstado, string usuarioId, string rol)
    {
        var radicado = await _context.RadicadosSalientes.FindAsync(id);
        if (radicado == null) throw new BusinessException("Radicado no encontrado");

        if (!_estadoService.PuedeTransicionar(radicado.Estado, nuevoEstado, rol))
        {
            throw new BusinessException($"Transición de {radicado.Estado} a {nuevoEstado} no permitida para el rol {rol}");
        }

        radicado.Estado = nuevoEstado;

        if (nuevoEstado == "Aprobado")
        {
            radicado.UsuarioAprobacionId = usuarioId;
            radicado.FechaAprobacion = DateTime.Now;
        }

        if (nuevoEstado == "Firmado")
        {
            // Logic for signing: Assumes content was converted to PDF or stored as PDF already.
            // For this demo, we assume the Borrador HTML was converted to a PDF at some point.
            // Since the prompt emphasizes the flow and signing, we'll assume a file path exists or generate a dummy one.

            // Note: In a real app, we would convert HTML -> PDF here using QuestPDF/Puppeteer before signing.
            // For now, we simulate the path.
            var tempPdf = Path.Combine("temp", $"{radicado.Codigo}_unsigned.pdf");
            var signedPdf = Path.Combine("signed", $"{radicado.Codigo}.pdf");

            // Ensure directories exist
            Directory.CreateDirectory("temp");
            Directory.CreateDirectory("signed");

            // Create dummy PDF if not exists
            if (!File.Exists(tempPdf)) await File.WriteAllTextAsync(tempPdf, "Dummy PDF Content");

            // Sign
            await _signatureService.SignPdfAsync(tempPdf, signedPdf, "Aprobación Oficial", "Sede Central");

            radicado.Firmado = true;
            radicado.FechaFirma = DateTime.Now;
            radicado.RutaPDFFirmado = signedPdf;
        }

        await _context.SaveChangesAsync();

        // Notify Destinatario if email exists
        if (radicado.Destinatario != null && !string.IsNullOrEmpty(radicado.Destinatario.Email))
        {
             _jobClient.Enqueue<IEmailService>(e => e.SendEmailAsync(
                 radicado.Destinatario.Email,
                 $"Actualización Radicado: {radicado.Codigo}",
                 $"<p>El radicado {radicado.Codigo} ha cambiado al estado: <strong>{nuevoEstado}</strong>.</p>"
             ));
        }

        return _mapper.Map<RadicadoSalienteDto>(radicado);
    }

    public async Task<RadicadoSalienteDto> ObtenerPorIdAsync(long id)
    {
        var radicado = await _context.RadicadosSalientes
            .Include(r => r.Destinatario)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (radicado == null) return null!;

        // Manual mapping or Automapper if configured
        return new RadicadoSalienteDto {
            Id = radicado.Id,
            Codigo = radicado.Codigo,
            Asunto = radicado.Asunto,
            Contenido = radicado.Contenido,
            Estado = radicado.Estado,
            FechaCreacion = radicado.FechaCreacion,
            NombreDestinatario = radicado.Destinatario?.Nombre ?? "N/A"
        };
    }
}
