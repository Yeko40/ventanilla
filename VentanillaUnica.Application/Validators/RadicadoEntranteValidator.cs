using FluentValidation;
using Microsoft.AspNetCore.Http;
using VentanillaUnica.Application.DTOs;

namespace VentanillaUnica.Application.Validators;

public class RadicadoEntranteValidator : AbstractValidator<CrearRadicadoEntranteDto> {
    public RadicadoEntranteValidator() {
        RuleFor(x => x.Asunto)
            .NotEmpty().WithMessage("El asunto es obligatorio")
            .MaximumLength(200).WithMessage("El asunto no puede superar 200 caracteres");

        RuleFor(x => x.Descripcion)
            .MaximumLength(2000).WithMessage("La descripción no puede superar 2000 caracteres");

        RuleFor(x => x.RemitenteId)
            .GreaterThan(0).WithMessage("Debe seleccionar un remitente válido");

        RuleFor(x => x.DependenciaAsignadaId)
            .GreaterThan(0).WithMessage("Debe asignar a una dependencia");

        RuleFor(x => x.Archivo)
            .NotNull().WithMessage("Debe adjuntar un archivo")
            .Must(BeValidPdf).WithMessage("Solo se permiten archivos PDF menores a 10MB");
    }

    private bool BeValidPdf(IFormFile file) {
        if (file == null) return false;
        var extension = Path.GetExtension(file.FileName).ToLower();
        var sizeMB = file.Length / (1024.0 * 1024.0);
        return extension == ".pdf" && sizeMB <= 10;
    }
}
