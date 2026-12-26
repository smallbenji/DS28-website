using System.Data.Common;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public partial class SitePageService(IDataDbContext dataDb)
    {
        private const int MaxSlugLength = 200;
        private const int MaxTitleLength = 200;
        private const int MaxSeoDescriptionLength = 300;
        private const int MaxBodyLength = 500_000;
        private const string DuplicateSlugMessage = "Der findes allerede en side med den adresse.";
        private const string NotFoundMessage = "Siden findes ikke.";

        private static readonly string[] ReservedFirstSegments = ["site", "api", "connect", "hangfire", "mcp", "nyt"];

        [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*(?:/[a-z0-9]+(?:-[a-z0-9]+)*)*$")]
        private static partial Regex SlugPattern();

        public async Task<List<SitePageListItemDto>> GetPages()
        {
            return await dataDb.SitePages
                .AsNoTracking()
                .OrderBy(page => page.Type)
                .ThenBy(page => page.Title)
                .Select(page => new SitePageListItemDto
                {
                    Id = page.Id,
                    Slug = page.Slug,
                    Type = page.Type,
                    Title = page.Title,
                    Status = page.Status,
                    PublishedAt = page.PublishedAt,
                    MenuOrder = page.MenuOrder,
                    UpdatedAt = page.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<ServiceResult<SitePageDto>> GetPage(int id)
        {
            var page = await dataDb.SitePages
                .AsNoTracking()
                .Where(candidate => candidate.Id == id)
                .Select(candidate => new SitePageDto
                {
                    Id = candidate.Id,
                    Slug = candidate.Slug,
                    Type = candidate.Type,
                    Title = candidate.Title,
                    Status = candidate.Status,
                    PublishedAt = candidate.PublishedAt,
                    MenuOrder = candidate.MenuOrder,
                    UpdatedAt = candidate.UpdatedAt,
                    Summary = candidate.Summary,
                    BodyHtml = candidate.BodyHtml,
                    HeroImageFileId = candidate.HeroImageFileId,
                    HeroImagePublicId = candidate.HeroImageFile != null ? candidate.HeroImageFile.PublicId : null,
                    SeoDescription = candidate.SeoDescription
                })
                .SingleOrDefaultAsync();
            if (page == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            return new ServiceResult<SitePageDto>(ServiceOutcome.Success, page);
        }

        public async Task<PublishedSitePageDto> GetPublishedPage(string slug, SitePageType type)
        {
            var normalized = NormalizeSlug(slug);
            if (normalized.Length == 0) return null;

            var now = DateTime.UtcNow;

            return await dataDb.SitePages
                .AsNoTracking()
                .Where(page => page.Slug == normalized
                    && page.Type == type
                    && page.Status == SitePageStatus.Published
                    && page.PublishedAt <= now)
                .Select(page => new PublishedSitePageDto
                {
                    Slug = page.Slug,
                    Type = page.Type,
                    Title = page.Title,
                    Summary = page.Summary,
                    BodyHtml = page.BodyHtml,
                    HeroImagePublicId = page.HeroImageFile != null && page.HeroImageFile.IsPublic ? page.HeroImageFile.PublicId : null,
                    PublishedAt = page.PublishedAt,
                    UpdatedAt = page.UpdatedAt,
                    SeoDescription = page.SeoDescription
                })
                .SingleOrDefaultAsync();
        }

        public async Task<SiteNewsPageDto> GetNews(int page, int pageSize)
        {
            var query = PublishedNews();
            var total = await query.CountAsync();
            var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            var current = Math.Clamp(page, 1, pageCount);

            var items = await query
                .Skip((current - 1) * pageSize)
                .Take(pageSize)
                .Select(ToNewsItem())
                .ToListAsync();

            return new SiteNewsPageDto
            {
                Items = items,
                Page = current,
                PageCount = pageCount
            };
        }

        public async Task<List<SiteNewsItemDto>> GetLatestNews(int count, string excludeSlug = null)
        {
            var exclude = NormalizeSlug(excludeSlug);

            return await PublishedNews()
                .Where(page => page.Slug != exclude)
                .Take(count)
                .Select(ToNewsItem())
                .ToListAsync();
        }

        public async Task<SiteNewsNeighboursDto> GetNewsNeighbours(string slug)
        {
            var normalized = NormalizeSlug(slug);
            var current = await PublishedNews()
                .Where(page => page.Slug == normalized)
                .Select(page => new { page.Id, page.PublishedAt })
                .SingleOrDefaultAsync();
            if (current == null) return new SiteNewsNeighboursDto();

            var older = await PublishedNews()
                .Where(page => page.PublishedAt < current.PublishedAt || (page.PublishedAt == current.PublishedAt && page.Id < current.Id))
                .Select(ToNewsItem())
                .FirstOrDefaultAsync();

            var newer = await PublishedNewsUnordered()
                .Where(page => page.PublishedAt > current.PublishedAt || (page.PublishedAt == current.PublishedAt && page.Id > current.Id))
                .OrderBy(page => page.PublishedAt)
                .ThenBy(page => page.Id)
                .Select(ToNewsItem())
                .FirstOrDefaultAsync();

            return new SiteNewsNeighboursDto
            {
                Older = older,
                Newer = newer
            };
        }

        public async Task<List<SiteMenuItemDto>> GetMenu()
        {
            var now = DateTime.UtcNow;

            return await dataDb.SitePages
                .AsNoTracking()
                .Where(page => page.Type == SitePageType.Page
                    && page.MenuOrder != null
                    && page.Status == SitePageStatus.Published
                    && page.PublishedAt <= now)
                .OrderBy(page => page.MenuOrder)
                .ThenBy(page => page.Title)
                .Select(page => new SiteMenuItemDto
                {
                    Title = page.Title,
                    Slug = page.Slug
                })
                .ToListAsync();
        }

        public async Task<HashSet<string>> GetPublishedPageSlugs(IEnumerable<string> slugs)
        {
            var wanted = slugs.Select(NormalizeSlug).Where(slug => slug.Length > 0).Distinct().ToList();
            if (wanted.Count == 0) return [];

            var now = DateTime.UtcNow;
            var published = await dataDb.SitePages
                .AsNoTracking()
                .Where(page => wanted.Contains(page.Slug)
                    && page.Type == SitePageType.Page
                    && page.Status == SitePageStatus.Published
                    && page.PublishedAt <= now)
                .Select(page => page.Slug)
                .ToListAsync();

            return published.ToHashSet();
        }

        public async Task<ServiceResult<SitePageDto>> CreatePage(SitePageUpsertDto data)
        {
            var validation = await Validate(data);
            if (validation != null) return validation;

            var page = new SitePage { Status = SitePageStatus.Draft };
            Apply(page, data);

            dataDb.SitePages.Add(page);
            try
            {
                await dataDb.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is DbException { SqlState: "23505" })
            {
                dataDb.Entry(page).State = EntityState.Detached;
                return new ServiceResult(ServiceOutcome.Conflict, DuplicateSlugMessage);
            }

            return await GetPage(page.Id);
        }

        public async Task<ServiceResult<SitePageDto>> UpdatePage(int id, SitePageUpsertDto data)
        {
            var validation = await Validate(data);
            if (validation != null) return validation;

            var page = await dataDb.SitePages.SingleOrDefaultAsync(candidate => candidate.Id == id);
            if (page == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            Apply(page, data);
            try
            {
                await dataDb.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is DbException { SqlState: "23505" })
            {
                dataDb.ChangeTracker.Clear();
                return new ServiceResult(ServiceOutcome.Conflict, DuplicateSlugMessage);
            }

            return await GetPage(page.Id);
        }

        public async Task<ServiceResult<SitePageDto>> SetPublished(int id, bool published)
        {
            var page = await dataDb.SitePages.SingleOrDefaultAsync(candidate => candidate.Id == id);
            if (page == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            page.Status = published ? SitePageStatus.Published : SitePageStatus.Draft;
            if (published) page.PublishedAt ??= DateTime.UtcNow;

            await dataDb.SaveChangesAsync();

            return await GetPage(page.Id);
        }

        public async Task<ServiceResult> DeletePage(int id)
        {
            var page = await dataDb.SitePages.SingleOrDefaultAsync(candidate => candidate.Id == id);
            if (page == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            dataDb.SitePages.Remove(page);
            await dataDb.SaveChangesAsync();

            return new ServiceResult(ServiceOutcome.Success);
        }

        private async Task<ServiceResult> Validate(SitePageUpsertDto data)
        {
            if (data == null) return new ServiceResult(ServiceOutcome.Invalid, "Siden mangler indhold.");
            if (string.IsNullOrWhiteSpace(data.Title)) return new ServiceResult(ServiceOutcome.Invalid, "Angiv en titel.");
            if (data.Title.Trim().Length > MaxTitleLength) return new ServiceResult(ServiceOutcome.Invalid, $"Titlen må højst være {MaxTitleLength} tegn.");
            if (data.Type == null || !Enum.IsDefined(data.Type.Value)) return new ServiceResult(ServiceOutcome.Invalid, "Angiv, om det er en side eller en nyhed.");

            var slug = NormalizeSlug(data.Slug);
            if (slug.Length == 0) return new ServiceResult(ServiceOutcome.Invalid, "Angiv en adresse.");
            if (slug.Length > MaxSlugLength) return new ServiceResult(ServiceOutcome.Invalid, $"Adressen må højst være {MaxSlugLength} tegn.");
            if (!SlugPattern().IsMatch(slug)) return new ServiceResult(ServiceOutcome.Invalid, "Adressen må kun indeholde a-z, tal og bindestreger, eventuelt delt med skråstreg.");
            if (ReservedFirstSegments.Contains(slug.Split('/')[0])) return new ServiceResult(ServiceOutcome.Invalid, "Adressen er reserveret.");

            if (data.SeoDescription?.Trim().Length > MaxSeoDescriptionLength) return new ServiceResult(ServiceOutcome.Invalid, $"SEO-beskrivelsen må højst være {MaxSeoDescriptionLength} tegn.");
            if (data.BodyHtml?.Length > MaxBodyLength) return new ServiceResult(ServiceOutcome.Invalid, "Brødteksten er for lang.");
            if (data.MenuOrder < 0) return new ServiceResult(ServiceOutcome.Invalid, "Menuplaceringen skal være 0 eller større.");

            if (data.HeroImageFileId != null)
            {
                var imageExists = await dataDb.StoredFiles.AnyAsync(file => file.Id == data.HeroImageFileId && file.IsPublic);
                if (!imageExists) return new ServiceResult(ServiceOutcome.Invalid, "Hovedbilledet findes ikke eller er ikke offentligt.");
            }

            return null;
        }

        private static void Apply(SitePage page, SitePageUpsertDto data)
        {
            page.Slug = NormalizeSlug(data.Slug);
            page.Type = data.Type.Value;
            page.Title = data.Title.Trim();
            page.Summary = string.IsNullOrWhiteSpace(data.Summary) ? null : data.Summary.Trim();
            page.BodyHtml = SiteHtmlSanitizer.Sanitize(data.BodyHtml);
            page.HeroImageFileId = data.HeroImageFileId;
            page.MenuOrder = data.MenuOrder;
            page.SeoDescription = string.IsNullOrWhiteSpace(data.SeoDescription) ? null : data.SeoDescription.Trim();
            if (data.PublishedAt != null) page.PublishedAt = data.PublishedAt.Value.ToUniversalTime();
        }

        private IQueryable<SitePage> PublishedNewsUnordered()
        {
            var now = DateTime.UtcNow;

            return dataDb.SitePages
                .AsNoTracking()
                .Where(page => page.Type == SitePageType.News
                    && page.Status == SitePageStatus.Published
                    && page.PublishedAt <= now);
        }

        private IQueryable<SitePage> PublishedNews()
        {
            return PublishedNewsUnordered()
                .OrderByDescending(page => page.PublishedAt)
                .ThenByDescending(page => page.Id);
        }

        private static Expression<Func<SitePage, SiteNewsItemDto>> ToNewsItem()
        {
            return page => new SiteNewsItemDto
            {
                Slug = page.Slug,
                Title = page.Title,
                Summary = page.Summary,
                PublishedAt = page.PublishedAt,
                HeroImagePublicId = page.HeroImageFile != null && page.HeroImageFile.IsPublic ? page.HeroImageFile.PublicId : null
            };
        }

        private static string NormalizeSlug(string slug)
        {
            return (slug ?? "").Trim().Trim('/').ToLowerInvariant();
        }
    }
}
