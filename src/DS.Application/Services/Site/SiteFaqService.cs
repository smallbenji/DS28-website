using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public class SiteFaqService(IDataDbContext dataDb)
    {
        private const int MaxQuestionLength = 300;
        private const int MaxAnswerLength = 100_000;
        private const string NotFoundMessage = "Spørgsmålet findes ikke.";

        public async Task<List<SiteFaqItemDto>> GetItems()
        {
            return await dataDb.SiteFaqItems
                .AsNoTracking()
                .OrderBy(item => item.SortOrder)
                .ThenBy(item => item.Id)
                .Select(item => new SiteFaqItemDto
                {
                    Id = item.Id,
                    Question = item.Question,
                    AnswerHtml = item.AnswerHtml,
                    SortOrder = item.SortOrder,
                    IsPublished = item.IsPublished,
                    UpdatedAt = item.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<List<PublishedSiteFaqItemDto>> GetPublishedItems()
        {
            return await dataDb.SiteFaqItems
                .AsNoTracking()
                .Where(item => item.IsPublished)
                .OrderBy(item => item.SortOrder)
                .ThenBy(item => item.Id)
                .Select(item => new PublishedSiteFaqItemDto
                {
                    Id = item.Id,
                    Question = item.Question,
                    AnswerHtml = item.AnswerHtml
                })
                .ToListAsync();
        }

        public async Task<ServiceResult<SiteFaqItemDto>> CreateItem(SiteFaqItemUpsertDto data)
        {
            var error = Validate(data);
            if (error != null) return new ServiceResult(ServiceOutcome.Invalid, error);

            var lastOrder = await dataDb.SiteFaqItems.MaxAsync(item => (int?)item.SortOrder) ?? 0;
            var item = new SiteFaqItem { SortOrder = lastOrder + 1 };
            Apply(item, data);
            dataDb.SiteFaqItems.Add(item);
            await dataDb.SaveChangesAsync();

            return new ServiceResult<SiteFaqItemDto>(ServiceOutcome.Success, ToDto(item));
        }

        public async Task<ServiceResult<SiteFaqItemDto>> UpdateItem(int id, SiteFaqItemUpsertDto data)
        {
            var error = Validate(data);
            if (error != null) return new ServiceResult(ServiceOutcome.Invalid, error);

            var item = await dataDb.SiteFaqItems.SingleOrDefaultAsync(candidate => candidate.Id == id);
            if (item == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            Apply(item, data);
            await dataDb.SaveChangesAsync();

            return new ServiceResult<SiteFaqItemDto>(ServiceOutcome.Success, ToDto(item));
        }

        public async Task<ServiceResult<List<SiteFaqItemDto>>> SetOrder(SiteFaqOrderDto data)
        {
            var ids = data?.Ids ?? [];
            var items = await dataDb.SiteFaqItems.ToListAsync();
            if (ids.Count != items.Count || ids.Distinct().Count() != ids.Count || !items.All(item => ids.Contains(item.Id)))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Rækkefølgen skal indeholde alle spørgsmål én gang.");
            }

            foreach (var item in items) item.SortOrder = ids.IndexOf(item.Id) + 1;
            await dataDb.SaveChangesAsync();

            return new ServiceResult<List<SiteFaqItemDto>>(ServiceOutcome.Success, await GetItems());
        }

        public async Task<ServiceResult> DeleteItem(int id)
        {
            var item = await dataDb.SiteFaqItems.SingleOrDefaultAsync(candidate => candidate.Id == id);
            if (item == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            dataDb.SiteFaqItems.Remove(item);
            await dataDb.SaveChangesAsync();

            return new ServiceResult(ServiceOutcome.Success);
        }

        private static string Validate(SiteFaqItemUpsertDto data)
        {
            if (data == null) return "Angiv spørgsmål og svar.";

            var question = data.Question?.Trim() ?? "";
            if (question.Length == 0) return "Skriv et spørgsmål.";
            if (question.Length > MaxQuestionLength) return $"Spørgsmålet må højst være {MaxQuestionLength} tegn.";
            if ((data.AnswerHtml?.Length ?? 0) > MaxAnswerLength) return "Svaret er for langt.";
            if (data.IsPublished && SiteHtmlSanitizer.Sanitize(data.AnswerHtml).Length == 0) return "Skriv et svar, før spørgsmålet udgives.";

            return null;
        }

        private static void Apply(SiteFaqItem item, SiteFaqItemUpsertDto data)
        {
            item.Question = data.Question.Trim();
            item.AnswerHtml = SiteHtmlSanitizer.Sanitize(data.AnswerHtml);
            item.IsPublished = data.IsPublished;
        }

        private static SiteFaqItemDto ToDto(SiteFaqItem item)
        {
            return new SiteFaqItemDto
            {
                Id = item.Id,
                Question = item.Question,
                AnswerHtml = item.AnswerHtml,
                SortOrder = item.SortOrder,
                IsPublished = item.IsPublished,
                UpdatedAt = item.UpdatedAt
            };
        }
    }
}
