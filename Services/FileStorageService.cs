using CarpoolApi.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CarpoolApi.Services;

public class FileStorageService : IFileStorageService
{
    private readonly string _uploadsPath;
    private readonly string? _baseUrl;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public FileStorageService(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;

        var configuredPath = configuration["Storage:UploadsPath"];
        _uploadsPath = !string.IsNullOrWhiteSpace(configuredPath)
            ? (Path.IsPathRooted(configuredPath) ? configuredPath : Path.Combine(environment.ContentRootPath, configuredPath))
            : Path.Combine(environment.ContentRootPath, "uploads");

        _baseUrl = configuration["Storage:BaseUrl"]?.TrimEnd('/');

        if (!Directory.Exists(_uploadsPath))
        {
            Directory.CreateDirectory(_uploadsPath);
        }
    }

    public async Task<string> SaveFileAsync(IFormFile file, string subFolder)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("El archivo es obligatorio y no puede estar vacío.");

        // Límite de 5 MB
        const long maxSizeBytes = 5 * 1024 * 1024;
        if (file.Length > maxSizeBytes)
            throw new InvalidOperationException("La imagen supera el tamaño máximo permitido de 5 MB.");

        // Validar extensión
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        if (!allowedExtensions.Contains(extension))
            throw new InvalidOperationException($"Formato '{extension}' no permitido. Solo se aceptan imágenes JPG, PNG o WEBP.");

        var targetFolder = Path.Combine(_uploadsPath, subFolder);
        if (!Directory.Exists(targetFolder))
        {
            Directory.CreateDirectory(targetFolder);
        }

        // Generar nombre único para evitar colisiones
        var uniqueFileName = $"{Guid.NewGuid():N}_{DateTime.UtcNow.Ticks}{extension}";
        var fullPath = Path.Combine(targetFolder, uniqueFileName);

        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var cleanSubFolder = subFolder.Replace('\\', '/').Trim('/');
        var relativeUrl = $"/uploads/{cleanSubFolder}/{uniqueFileName}";

        if (!string.IsNullOrEmpty(_baseUrl))
        {
            return $"{_baseUrl}{relativeUrl}";
        }

        var request = _httpContextAccessor.HttpContext?.Request;
        if (request != null)
        {
            return $"{request.Scheme}://{request.Host}{relativeUrl}";
        }

        return relativeUrl;
    }

    public Task<bool> DeleteFileAsync(string fileUrlOrPath)
    {
        if (string.IsNullOrWhiteSpace(fileUrlOrPath))
            return Task.FromResult(false);

        try
        {
            const string uploadsMarker = "/uploads/";
            var markerIndex = fileUrlOrPath.IndexOf(uploadsMarker, StringComparison.OrdinalIgnoreCase);
            if (markerIndex == -1)
            {
                // Es una URL externa (por ejemplo foto de Google https://lh3.googleusercontent.com/...)
                return Task.FromResult(false);
            }

            var relativePath = fileUrlOrPath.Substring(markerIndex + uploadsMarker.Length);
            // Reemplazar separadores para el SO correspondiente
            relativePath = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_uploadsPath, relativePath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return Task.FromResult(true);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FileStorageService] Error al intentar eliminar archivo '{fileUrlOrPath}': {ex.Message}");
        }

        return Task.FromResult(false);
    }
}
