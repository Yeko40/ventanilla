using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VentanillaUnica.Application.DTOs;
using VentanillaUnica.Application.Interfaces;

namespace VentanillaUnica.Web.Controllers;

[Authorize]
public class RadicadoSalienteController : Controller
{
    private readonly IRadicadoSalienteService _service;
    private readonly Infrastructure.Data.VentanillaDbContext _context; // Inject context for concurrency check demonstration

    public RadicadoSalienteController(IRadicadoSalienteService service, Infrastructure.Data.VentanillaDbContext context)
    {
        _service = service;
        _context = context;
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CrearRadicadoSalienteDto dto)
    {
        // Get Dependencia from Claims
        var depIdStr = User.FindFirst("DependenciaId")?.Value;
        dto.DependenciaOrigenId = int.TryParse(depIdStr, out int depId) ? depId : 1; // Fallback to 1 for demo if claim missing
        dto.UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "sys";

        try {
            var radicado = await _service.CrearBorradorAsync(dto);
            TempData["Success"] = $"Borrador creado: {radicado.Codigo}";
            return RedirectToAction("Index", "Radicacion"); // Redirect to inbox for now
        } catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex) {
             var entry = ex.Entries.Single();
             var databaseValues = await entry.GetDatabaseValuesAsync();

             if (databaseValues == null) {
                 return NotFound("El registro fue eliminado por otro usuario");
             }

             return Conflict(new {
                 message = "Otro usuario modificó este registro. Recarga la página.",
                 currentValues = databaseValues.ToObject()
             });
        } catch (Exception ex) {
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }
}
