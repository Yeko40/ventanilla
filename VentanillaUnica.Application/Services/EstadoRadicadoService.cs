namespace VentanillaUnica.Application.Services;

public record Transicion(string EstadoDestino, string[] RolesPermitidos);

public class EstadoRadicadoService {
    private readonly Dictionary<string, List<Transicion>> _transiciones = new() {
        ["Borrador"] = new() {
            new("Revisión", new[] { "Usuario", "JefeDependencia" })
        },
        ["Revisión"] = new() {
            new("Aprobado", new[] { "JefeDependencia" }),
            new("Rechazado", new[] { "JefeDependencia" })
        },
        ["Aprobado"] = new() {
            new("Firmado", new[] { "SecretarioGeneral" })
        },
        ["Rechazado"] = new() {
            new("Borrador", new[] { "Usuario" })
        }
    };

    public bool PuedeTransicionar(string estadoActual, string nuevoEstado, string rolUsuario) {
        if (!_transiciones.ContainsKey(estadoActual)) return false;

        var transicion = _transiciones[estadoActual]
            .FirstOrDefault(t => t.EstadoDestino == nuevoEstado);

        return transicion != null && transicion.RolesPermitidos.Contains(rolUsuario);
    }
}
