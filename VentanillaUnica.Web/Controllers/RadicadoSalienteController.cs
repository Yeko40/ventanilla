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

    [HttpGet]
    public async Task<IActionResult> Manage(long id)
    {
        var radicado = await _service.ObtenerPorIdAsync(id);
        if (radicado == null) return NotFound();
        return View(radicado);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transition(long id, string state)
    {
        try {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "sys";
            // In real world, use claims to determine role. For demo, assuming role based on username or hardcoded permission logic
            // The service checks role strings. We need to map current user claims to that string.
            // For this demo, let's assume if you are "admin" you are "JefeDependencia" and "SecretarioGeneral" for testing flow.
            // Or just pass a role implied by the button.

            // To make the demo work without complex role seeding, we will pass "JefeDependencia" if user is not anonymous.
            // Ideally: var role = User.IsInRole("JefeDependencia") ? "JefeDependencia" : ...

            string role = "Usuario"; // Default
            if (User.IsInRole("Administrador") || User.Identity?.Name == "admin") role = "JefeDependencia";
            if (state == "Firmado") role = "SecretarioGeneral"; // Hack for demo flow to allow final step

            await _service.TransicionarEstadoAsync(id, state, userId, role);
            TempData["Success"] = $"Estado actualizado a {state}";
        } catch (Exception ex) {
            TempData["Error"] = $"Error al cambiar estado: {ex.Message}";
        }

        return RedirectToAction(nameof(Manage), new { id });
    }
}
