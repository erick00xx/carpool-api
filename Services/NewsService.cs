using CarpoolApi.Data;
using CarpoolApi.DTOs;
using CarpoolApi.Models;
using CarpoolApi.Services.Interfaces;
using CarpoolApi.Shared;
using Microsoft.EntityFrameworkCore;

namespace CarpoolApi.Services;

public class NewsService : INewsService
{
    private readonly ApplicationDbContext _context;

    public NewsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<IEnumerable<NewsDto>>> GetNewsAsync(NewsFilterDto filter, bool isAdmin = false)
    {
        var query = _context.News.AsNoTracking().AsQueryable();

        // Control de visibilidad según rol
        if (!isAdmin)
        {
            query = query.Where(n => n.IsActive);
        }
        else if (filter.IsActive.HasValue)
        {
            query = query.Where(n => n.IsActive == filter.IsActive.Value);
        }

        // Filtro por universidad (noticias de su universidad o comunicados generales donde UniversityId es null)
        if (filter.UniversityId.HasValue)
        {
            query = query.Where(n => n.UniversityId == filter.UniversityId.Value || n.UniversityId == null);
        }

        // Filtro por categoría
        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var categoryLower = filter.Category.Trim().ToLower();
            query = query.Where(n => n.Category != null && n.Category.ToLower() == categoryLower);
        }

        // Filtro por noticias destacadas/importantes
        if (filter.IsImportant.HasValue)
        {
            query = query.Where(n => n.IsImportant == filter.IsImportant.Value);
        }

        // Filtro por texto en título, resumen o contenido
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(n => n.Title.ToLower().Contains(term) ||
                                     (n.Summary != null && n.Summary.ToLower().Contains(term)) ||
                                     n.Content.ToLower().Contains(term));
        }

        var totalRecords = await query.CountAsync();
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : filter.PageSize;

        // Primero noticias importantes fijadas, luego las más recientes
        var pagedNews = await query
            .OrderByDescending(n => n.IsImportant)
            .ThenByDescending(n => n.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var authorIds = pagedNews.Where(n => n.CreatedBy.HasValue).Select(n => n.CreatedBy!.Value).Distinct().ToList();
        var universityIds = pagedNews.Where(n => n.UniversityId.HasValue).Select(n => n.UniversityId!.Value).Distinct().ToList();

        var authors = await _context.Users
            .AsNoTracking()
            .Where(u => authorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim());

        var universities = await _context.Universities
            .AsNoTracking()
            .Where(u => universityIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name);

        var items = pagedNews.Select(n => new NewsDto
        {
            Id = n.Id,
            UniversityId = n.UniversityId,
            UniversityName = n.UniversityId.HasValue && universities.TryGetValue(n.UniversityId.Value, out var uName)
                ? uName
                : (n.UniversityId == null ? "General / UPT" : null),
            Title = n.Title,
            Summary = n.Summary,
            Content = n.Content,
            ImageUrl = n.ImageUrl,
            ExternalUrl = n.ExternalUrl,
            Category = n.Category,
            IsImportant = n.IsImportant,
            IsActive = n.IsActive,
            CreatedAt = n.CreatedAt,
            UpdatedAt = n.UpdatedAt,
            CreatedBy = n.CreatedBy,
            AuthorName = n.CreatedBy.HasValue && authors.TryGetValue(n.CreatedBy.Value, out var authorName)
                ? authorName
                : "Administración UPT"
        }).ToList();

        return PagedResult<IEnumerable<NewsDto>>.Ok(items, pageNumber, pageSize, totalRecords);
    }

    public async Task<Result<NewsDto>> GetNewsByIdAsync(Guid id, bool isAdmin = false)
    {
        var news = await _context.News.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id);
        if (news == null)
            return Result<NewsDto>.Fail("Noticia no encontrada.", 404);

        if (!isAdmin && !news.IsActive)
            return Result<NewsDto>.Fail("La noticia solicitada no se encuentra disponible.", 404);

        string? authorName = "Administración UPT";
        if (news.CreatedBy.HasValue)
        {
            var author = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == news.CreatedBy.Value);
            if (author != null)
            {
                authorName = $"{author.FirstName} {author.LastName}".Trim();
            }
        }

        string? universityName = null;
        if (news.UniversityId.HasValue)
        {
            var university = await _context.Universities.AsNoTracking().FirstOrDefaultAsync(u => u.Id == news.UniversityId.Value);
            universityName = university?.Name;
        }
        else
        {
            universityName = "General / UPT";
        }

        return Result<NewsDto>.Ok(new NewsDto
        {
            Id = news.Id,
            UniversityId = news.UniversityId,
            UniversityName = universityName,
            Title = news.Title,
            Summary = news.Summary,
            Content = news.Content,
            ImageUrl = news.ImageUrl,
            ExternalUrl = news.ExternalUrl,
            Category = news.Category,
            IsImportant = news.IsImportant,
            IsActive = news.IsActive,
            CreatedAt = news.CreatedAt,
            UpdatedAt = news.UpdatedAt,
            CreatedBy = news.CreatedBy,
            AuthorName = authorName
        });
    }

    public async Task<Result<NewsDto>> CreateNewsAsync(CreateNewsDto dto, Guid createdByUserId, Guid? userUniversityId = null)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return Result<NewsDto>.Fail("El título de la noticia es obligatorio.");

        if (string.IsNullOrWhiteSpace(dto.Content))
            return Result<NewsDto>.Fail("El contenido de la noticia es obligatorio.");

        var targetUniversityId = dto.UniversityId ?? userUniversityId;
        if (targetUniversityId.HasValue)
        {
            var universityExists = await _context.Universities.AnyAsync(u => u.Id == targetUniversityId.Value);
            if (!universityExists)
                return Result<NewsDto>.Fail("La universidad especificada no existe.");
        }

        var news = new News
        {
            Title = dto.Title.Trim(),
            Summary = dto.Summary?.Trim(),
            Content = dto.Content.Trim(),
            ImageUrl = dto.ImageUrl?.Trim(),
            ExternalUrl = dto.ExternalUrl?.Trim(),
            Category = dto.Category?.Trim(),
            IsImportant = dto.IsImportant,
            IsActive = true,
            UniversityId = targetUniversityId,
            CreatedBy = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.News.Add(news);
        await _context.SaveChangesAsync();

        return await GetNewsByIdAsync(news.Id, isAdmin: true);
    }

    public async Task<Result<NewsDto>> UpdateNewsAsync(Guid id, UpdateNewsDto dto, Guid updatedByUserId)
    {
        var news = await _context.News.FirstOrDefaultAsync(n => n.Id == id);
        if (news == null)
            return Result<NewsDto>.Fail("Noticia no encontrada.", 404);

        if (string.IsNullOrWhiteSpace(dto.Title))
            return Result<NewsDto>.Fail("El título de la noticia es obligatorio.");

        if (string.IsNullOrWhiteSpace(dto.Content))
            return Result<NewsDto>.Fail("El contenido de la noticia es obligatorio.");

        if (dto.UniversityId.HasValue)
        {
            var universityExists = await _context.Universities.AnyAsync(u => u.Id == dto.UniversityId.Value);
            if (!universityExists)
                return Result<NewsDto>.Fail("La universidad especificada no existe.");
        }

        news.Title = dto.Title.Trim();
        news.Summary = dto.Summary?.Trim();
        news.Content = dto.Content.Trim();
        news.ImageUrl = dto.ImageUrl?.Trim();
        news.ExternalUrl = dto.ExternalUrl?.Trim();
        news.Category = dto.Category?.Trim();
        news.IsImportant = dto.IsImportant;
        news.IsActive = dto.IsActive;
        news.UniversityId = dto.UniversityId;
        news.UpdatedAt = DateTime.UtcNow;
        news.UpdatedBy = updatedByUserId;

        await _context.SaveChangesAsync();

        return await GetNewsByIdAsync(news.Id, isAdmin: true);
    }

    public async Task<Result<bool>> ToggleNewsStatusAsync(Guid id, Guid updatedByUserId)
    {
        var news = await _context.News.FirstOrDefaultAsync(n => n.Id == id);
        if (news == null)
            return Result<bool>.Fail("Noticia no encontrada.", 404);

        news.IsActive = !news.IsActive;
        news.UpdatedAt = DateTime.UtcNow;
        news.UpdatedBy = updatedByUserId;

        await _context.SaveChangesAsync();
        return Result<bool>.Ok(news.IsActive);
    }

    public async Task<Result<bool>> DeleteNewsAsync(Guid id, Guid updatedByUserId, bool permanent = false)
    {
        var news = await _context.News.FirstOrDefaultAsync(n => n.Id == id);
        if (news == null)
            return Result<bool>.Fail("Noticia no encontrada.", 404);

        if (permanent)
        {
            _context.News.Remove(news);
        }
        else
        {
            news.IsActive = false;
            news.UpdatedAt = DateTime.UtcNow;
            news.UpdatedBy = updatedByUserId;
        }

        await _context.SaveChangesAsync();
        return Result<bool>.Ok(true);
    }
}
