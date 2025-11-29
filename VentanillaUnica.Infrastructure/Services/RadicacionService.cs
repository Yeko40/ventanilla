using AutoMapper;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VentanillaUnica.Application.DTOs;
using VentanillaUnica.Application.Interfaces;
using VentanillaUnica.Domain.Entities;
using VentanillaUnica.Domain.Exceptions;
using VentanillaUnica.Infrastructure.Data;
using System.Data;

namespace VentanillaUnica.Infrastructure.Services;

public class RadicacionService : IRadicacionService {
    private readonly VentanillaDbContext _context;
    private readonly IStorageService _storage;
    private readonly IBackgroundJobClient _jobClient;
    private readonly ILogger<RadicacionService> _logger;
    private readonly IMapper _mapper;
    private readonly IEmailService _emailService;

    public RadicacionService(
        VentanillaDbContext context,
        IStorageService storage,
        IBackgroundJobClient jobClient,
        ILogger<RadicacionService> logger,
        IMapper mapper,
        IEmailService emailService) {
        _context = context;
        _storage = storage;
        _jobClient = jobClient;
        _logger = logger;
        _mapper = mapper;
        _emailService = emailService;
    }

    public async Task<RadicadoEntranteDto> CrearRadicadoAsync(CrearRadicadoEntranteDto dto) {
        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try {
            // 1. Validar o crear remitente
            var remitente = await _context.Remitentes
                .FirstOrDefaultAsync(r => r.Id == dto.RemitenteId);

            if (remitente == null) throw new BusinessException("Remitente no encontrado");

            // 2. Generar consecutivo
            var año = DateTime.Now.Year;
            var ultimoConsecutivo = await _context.RadicadosEntrantes
                .Where(r => r.FechaRecepcion.Year == año)
                .OrderByDescending(r => r.Id)
                .Select(r => r.Codigo)
                .FirstOrDefaultAsync();

            int nuevoConsecutivo = 1;
            if (!string.IsNullOrEmpty(ultimoConsecutivo)) {
                var partes = ultimoConsecutivo.Split('-');
                if (partes.Length > 1 && int.TryParse(partes[1].Substring(4), out int seq)) {
                    nuevoConsecutivo = seq + 1;
                }
            }

            var codigo = $"ENTRADA-{año}{nuevoConsecutivo:D6}";

            // 3. Guardar archivo
            var storageResult = await _storage.SaveFileAsync(
                dto.Archivo.OpenReadStream(),
                $"ENTRADA_{año}{nuevoConsecutivo:D6}_{Guid.NewGuid()}.pdf",
                $"{año}/{DateTime.Now.Month:D2}"
            );

            if (!storageResult.Success) {
                throw new BusinessException($"Error al guardar archivo: {storageResult.ErrorMessage}");
            }

            // 4. Crear radicado
            var radicado = new RadicadoEntrante {
                Codigo = codigo,
                FechaRecepcion = DateTime.Now,
                Asunto = dto.Asunto,
                Descripcion = dto.Descripcion,
                MedioRecepcion = dto.MedioRecepcion,
                RemitenteId = dto.RemitenteId,
                DependenciaAsignadaId = dto.DependenciaAsignadaId,
                EstadoGestion = "Pendiente",
                FechaVencimiento = DateTime.Now.AddDays(15), // Default 15 days term
                RutaArchivo = storageResult.RelativePath,
                NombreArchivo = dto.Archivo.FileName,
                HashArchivo = storageResult.Hash,
                UsuarioCreacionId = dto.UsuarioId,
                FechaCreacion = DateTime.Now
            };

            _context.RadicadosEntrantes.Add(radicado);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            // Fix navigation properties for AutoMapper
            radicado.Remitente = remitente;
            // Fetch Dependencia if needed for mapping response immediately
            if (radicado.DependenciaAsignada == null) {
                radicado.DependenciaAsignada = await _context.Dependencias.FindAsync(dto.DependenciaAsignadaId) ?? new Dependencia { Nombre = "N/A" };
            }

            // 5. Encolar Job de generación de sticker
            _jobClient.Enqueue<IStickerService>(s => s.GenerarStickerAsync(radicado.Id));

            // 6. Enviar notificación (Fire-and-forget via Hangfire or direct async depending on reqs. Using direct for simplicity here or could be backgrounded)
            if (!string.IsNullOrEmpty(remitente.Email)) {
                 _jobClient.Enqueue<IEmailService>(e => e.SendEmailAsync(
                     remitente.Email,
                     $"Radicado Recibido: {radicado.Codigo}",
                     $"<h1>Radicado Exitoso</h1><p>Su radicado ha sido recibido con el número <strong>{radicado.Codigo}</strong>.</p>"
                 ));
            }

            _logger.LogInformation("Radicado {Codigo} creado exitosamente", codigo);

            return _mapper.Map<RadicadoEntranteDto>(radicado);

        } catch (Exception ex) {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al crear radicado");
            throw;
        }
    }

    public async Task<RemitenteDto> BuscarOCrearRemitenteAsync(RemitenteDto dto) {
        var remitente = await _context.Remitentes
            .FirstOrDefaultAsync(r => r.NumeroDocumento == dto.NumeroDocumento);

        if (remitente == null) {
            remitente = _mapper.Map<Remitente>(dto);
            _context.Remitentes.Add(remitente);
            await _context.SaveChangesAsync();
        }

        return _mapper.Map<RemitenteDto>(remitente);
    }
}
