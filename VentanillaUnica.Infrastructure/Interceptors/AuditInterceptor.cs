using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using VentanillaUnica.Domain.Entities;

namespace VentanillaUnica.Infrastructure.Interceptors;

public class AuditInterceptor : SaveChangesInterceptor {
    private readonly IHttpContextAccessor _httpContext;

    public AuditInterceptor(IHttpContextAccessor httpContext) {
        _httpContext = httpContext;
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default) {

        var context = eventData.Context;
        if (context == null) return result;

        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added ||
                       e.State == EntityState.Modified ||
                       e.State == EntityState.Deleted)
            .ToList();

        var usuario = _httpContext.HttpContext?.User?.Identity?.Name ?? "Sistema";
        var ip = _httpContext.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "N/A";

        foreach (var entry in entries) {
            // Skip AuditLog entries to avoid infinite loop
            if (entry.Entity is AuditLog) continue;

            var auditLog = new AuditLog {
                Usuario = usuario,
                Tabla = entry.Entity.GetType().Name,
                Accion = entry.State.ToString(),
                // RegistroId will be set after SaveChanges for Added entities, but logic here assumes we have it or can get it?
                // For Added entities, ID is temporary until saved.
                // Usually we need to split this into two steps: BeforeSave and AfterSave.
                // But the prompt example does it in SavingChangesAsync using GetPrimaryKeyValue which might fail for Added entities with generated keys.
                // However, I will follow the prompt's snippet as close as possible.
                // The prompt snippet calls GetPrimaryKeyValue(entry).
                RegistroId = (entry.State != EntityState.Added) ? GetPrimaryKeyValue(entry) : 0,
                JsonAntes = entry.State == EntityState.Modified
                    ? JsonSerializer.Serialize(entry.OriginalValues.ToObject())
                    : null,
                JsonDespues = entry.State != EntityState.Deleted
                    ? JsonSerializer.Serialize(entry.CurrentValues.ToObject())
                    : null,
                Fecha = DateTime.Now,
                DireccionIP = ip
            };

            context.Set<AuditLog>().Add(auditLog);
        }

        return result;
    }

    private long GetPrimaryKeyValue(EntityEntry entry) {
        var keyName = entry.Metadata.FindPrimaryKey()?.Properties
            .Select(x => x.Name).Single();
        if (keyName == null) return 0;
        return Convert.ToInt64(entry.Property(keyName).CurrentValue);
    }
}
