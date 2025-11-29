using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VentanillaUnica.Application.DTOs;
using VentanillaUnica.Application.Interfaces;
using VentanillaUnica.Infrastructure.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VentanillaUnica.Domain.Entities;

namespace VentanillaUnica.Web.Controllers;

[Authorize]
public class RadicacionController : Controller {
    private readonly IRadicacionService _radicacionService;
    private readonly VentanillaDbContext _context;

    public RadicacionController(IRadicacionService radicacionService, VentanillaDbContext context) {
        _radicacionService = radicacionService;
        _context = context;
    }

    public IActionResult Index() {
        return View();
    }

    public IActionResult Create() {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CrearRadicadoEntranteDto dto) {
        if (!ModelState.IsValid) {
            return View(dto);
        }

        try {
            dto.UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Anonymous";
            var radicado = await _radicacionService.CrearRadicadoAsync(dto);
            TempData["Success"] = $"Radicado creado: {radicado.Codigo}";
            return RedirectToAction(nameof(Index));
        } catch (Exception ex) {
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    [HttpPost]
    public async Task<IActionResult> GetRadicadosJson() {
        // DataTables parameters
        var draw = Request.Form["draw"].FirstOrDefault();
        var start = Request.Form["start"].FirstOrDefault();
        var length = Request.Form["length"].FirstOrDefault();
        var searchValue = Request.Form["search[value]"].FirstOrDefault();

        int pageSize = length != null ? Convert.ToInt32(length) : 10;
        int skip = start != null ? Convert.ToInt32(start) : 0;

        // Query
        var query = _context.RadicadosEntrantes
            .Include(r => r.Remitente)
            .Include(r => r.DependenciaAsignada)
            .AsQueryable();

        // Security: Filter by dependency if needed (example logic)
        var userDepId = User.FindFirst("DependenciaId")?.Value;
        if (!string.IsNullOrEmpty(userDepId) && int.TryParse(userDepId, out int depId))
        {
            query = query.Where(r => r.DependenciaAsignadaId == depId);
        }

        // Search
        if (!string.IsNullOrEmpty(searchValue)) {
            query = query.Where(r =>
                r.Codigo.Contains(searchValue) ||
                r.Asunto.Contains(searchValue) ||
                r.Remitente.Nombre.Contains(searchValue)
            );
        }

        // Total records
        var recordsTotal = await query.CountAsync();

        // Pagination
        var data = await query
            .OrderByDescending(r => r.FechaRecepcion)
            .Skip(skip)
            .Take(pageSize)
            .Select(r => new {
                r.Id,
                r.Codigo,
                FechaRecepcion = r.FechaRecepcion.ToString("yyyy-MM-dd HH:mm"),
                r.Asunto,
                Remitente = r.Remitente.Nombre,
                Dependencia = r.DependenciaAsignada.Nombre,
                r.EstadoGestion,
                FechaVencimiento = r.FechaVencimiento.HasValue ? r.FechaVencimiento.Value.ToString("yyyy-MM-dd") : null,
                Acciones = "" // Placeholder for buttons
            })
            .ToListAsync();

        return Json(new { draw = draw, recordsFiltered = recordsTotal, recordsTotal = recordsTotal, data = data });
    }

    [HttpGet]
    public async Task<IActionResult> BuscarRemitentes(string term) {
        if (string.IsNullOrEmpty(term)) return Json(new List<object>());

        var remitentes = await _context.Remitentes
            .Where(r => r.NumeroDocumento.Contains(term) || r.Nombre.Contains(term))
            .Take(10)
            .Select(r => new {
                id = r.Id,
                text = $"{r.NumeroDocumento} - {r.Nombre}"
            })
            .ToListAsync();

        return Json(new { results = remitentes });
    }

    [HttpPost]
    public async Task<IActionResult> CrearRemitente([FromBody] RemitenteDto dto) {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var remitente = await _radicacionService.BuscarOCrearRemitenteAsync(dto);
        return Json(new {
            id = remitente.Id,
            text = $"{remitente.NumeroDocumento} - {remitente.Nombre}"
        });
    }

    [HttpGet]
    public async Task<IActionResult> DescargarSticker(long id)
    {
        var radicado = await _context.RadicadosEntrantes.FindAsync(id);
        if (radicado == null) return NotFound();

        // In a real scenario, StickerService saves to temp path or blob.
        // For now, we assume file exists in temp_stickers
        var path = Path.Combine("temp_stickers", $"{radicado.Codigo}.pdf");

        // If not generated yet (async job), generate on fly for demo
        if (!System.IO.File.Exists(path)) {
             // Create folder if missing
             Directory.CreateDirectory("temp_stickers");
             // Force generation synchronously for UI demo
             var stickerService = HttpContext.RequestServices.GetService<Application.Interfaces.IStickerService>();
             if (stickerService != null) await stickerService.GenerarStickerAsync(id);
        }

        if (System.IO.File.Exists(path))
        {
            var bytes = await System.IO.File.ReadAllBytesAsync(path);
            return File(bytes, "application/pdf", $"Sticker_{radicado.Codigo}.pdf");
        }

        return NotFound("El sticker aún se está generando. Intente en un momento.");
    }
}
