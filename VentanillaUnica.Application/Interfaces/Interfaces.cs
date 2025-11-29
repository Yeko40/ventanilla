using VentanillaUnica.Application.DTOs;

namespace VentanillaUnica.Application.Interfaces;

public interface IRadicacionService
{
    Task<RadicadoEntranteDto> CrearRadicadoAsync(CrearRadicadoEntranteDto dto);
    Task<RemitenteDto> BuscarOCrearRemitenteAsync(RemitenteDto dto);
}

public interface IStorageService {
    Task<StorageResult> SaveFileAsync(Stream fileStream, string fileName, string folder);
    Task<Stream> GetFileAsync(string relativePath);
    Task<bool> DeleteFileAsync(string relativePath);
    Task<bool> FileExistsAsync(string relativePath);
    string GenerateFileName(string prefix, string extension);
}

public class StorageResult {
    public bool Success { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}

public interface IStickerService
{
    Task GenerarStickerAsync(long radicadoId);
}
