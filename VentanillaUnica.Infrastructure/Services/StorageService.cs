using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using VentanillaUnica.Application.Interfaces;

namespace VentanillaUnica.Infrastructure.Services;

public class StorageService : IStorageService {
    private readonly string _rootPath;

    public StorageService(IConfiguration configuration) {
        _rootPath = configuration["Storage:RootPath"] ?? "C:\\Uploads\\VentanillaUnica";
    }

    public async Task<StorageResult> SaveFileAsync(Stream fileStream, string fileName, string folder) {
        try {
            var folderPath = Path.Combine(_rootPath, folder);
            if (!Directory.Exists(folderPath)) {
                Directory.CreateDirectory(folderPath);
            }

            var fullPath = Path.Combine(folderPath, fileName);
            var relativePath = Path.Combine(folder, fileName);

            using (var fileDest = new FileStream(fullPath, FileMode.Create)) {
                await fileStream.CopyToAsync(fileDest);
            }

            // Calculate Hash
            fileStream.Position = 0;
            using var sha256 = SHA256.Create();
            var hashBytes = await sha256.ComputeHashAsync(fileStream);
            var hash = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();

            return new StorageResult {
                Success = true,
                RelativePath = relativePath,
                FullPath = fullPath,
                Hash = hash
            };
        } catch (Exception ex) {
            return new StorageResult {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<Stream> GetFileAsync(string relativePath) {
        var fullPath = Path.Combine(_rootPath, relativePath);
        if (!File.Exists(fullPath)) throw new FileNotFoundException("Archivo no encontrado");
        return new FileStream(fullPath, FileMode.Open, FileAccess.Read);
    }

    public Task<bool> DeleteFileAsync(string relativePath) {
        var fullPath = Path.Combine(_rootPath, relativePath);
        if (File.Exists(fullPath)) {
            File.Delete(fullPath);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<bool> FileExistsAsync(string relativePath) {
        var fullPath = Path.Combine(_rootPath, relativePath);
        return Task.FromResult(File.Exists(fullPath));
    }

    public string GenerateFileName(string prefix, string extension) {
        return $"{prefix}_{Guid.NewGuid()}{extension}";
    }
}
