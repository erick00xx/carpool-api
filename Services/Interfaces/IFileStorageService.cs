using Microsoft.AspNetCore.Http;

namespace CarpoolApi.Services.Interfaces;

public interface IFileStorageService
{
    /// <summary>
    /// Guarda un archivo subido en el disco local dentro de la subcarpeta indicada (ej: "avatars").
    /// Devuelve la URL pública accesible.
    /// </summary>
    Task<string> SaveFileAsync(IFormFile file, string subFolder);

    /// <summary>
    /// Elimina un archivo físico del disco a partir de su URL o ruta relativa (si es almacenamiento local).
    /// </summary>
    Task<bool> DeleteFileAsync(string fileUrlOrPath);
}
