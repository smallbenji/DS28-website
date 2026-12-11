using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Finance
{
    public class FinanceTreeService(IDataDbContext dataDb)
    {
        private const int MaxNameLength = 160;
        private const decimal MaxStoredAmountDkk = 999_999_999_999.99m;

        public async Task<FinanceTreeDto> GetTree(CancellationToken cancellationToken)
        {
            var entries = await dataDb.FinanceEntries.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new FinanceEntryDto
                {
                    Id = x.Id,
                    CategoryId = x.CategoryId,
                    ActivityId = x.ActivityId,
                    Name = x.Name,
                    BudgetDkk = x.BudgetDkk,
                    ActualDkk = x.ActualDkk,
                    Version = x.Version,
                })
                .ToListAsync(cancellationToken);
            var categories = await dataDb.FinanceCategories.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new FinanceCategoryDto
                {
                    Id = x.Id,
                    Kind = x.Kind,
                    ParentId = x.ParentId,
                    Name = x.Name,
                    Version = x.Version,
                })
                .ToListAsync(cancellationToken);

            return new FinanceTreeDto { Categories = categories, Entries = entries };
        }

        public async Task<ServiceResult<FinanceCategoryDto>> CreateCategory(FinanceCategoryCreateDto data, CancellationToken cancellationToken)
        {
            if (!Enum.IsDefined(data.Kind) || !IsValidName(data.Name))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg indtægter eller udgifter og angiv et gyldigt navn.");
            }

            if (data.ParentId is int parentId && !await dataDb.FinanceCategories
                .AnyAsync(x => x.Id == parentId && x.Kind == data.Kind, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Overkategorien skal findes under samme type.");
            }

            var category = new FinanceCategory { Name = data.Name.Trim(), Kind = data.Kind, ParentId = data.ParentId };
            dataDb.FinanceCategories.Add(category);
            await dataDb.SaveChangesAsync(cancellationToken);

            return CategoryResult(category);
        }

        public async Task<ServiceResult<FinanceCategoryDto>> UpdateCategory(int id, FinanceCategoryUpdateDto data, CancellationToken cancellationToken)
        {
            if (!IsValidName(data.Name) || data.Version < 1)
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Angiv et gyldigt navn og en version.");
            }

            var category = await dataDb.FinanceCategories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (category == null) return new ServiceResult(ServiceOutcome.NotFound);
            if (category.Version != data.Version) return VersionConflict();

            category.Name = data.Name.Trim();
            category.Version++;

            return await SaveUpdate(cancellationToken) ? CategoryResult(category) : VersionConflict();
        }

        public async Task<ServiceResult<FinanceEntryDto>> CreateEntry(FinanceEntryCreateDto data, CancellationToken cancellationToken)
        {
            if (!IsValidEntry(data.Name, data.BudgetDkk, data.ActualDkk)) return InvalidEntry();

            if (!await dataDb.FinanceCategories.AnyAsync(x => x.Id == data.CategoryId, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende kategori.");
            }

            if (!await ActivityExists(data.ActivityId, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende aktivitet.");
            }

            var entry = new FinanceEntry
            {
                CategoryId = data.CategoryId,
                ActivityId = data.ActivityId,
                Name = data.Name.Trim(),
                BudgetDkk = data.BudgetDkk,
                ActualDkk = data.ActualDkk,
            };

            dataDb.FinanceEntries.Add(entry);
            await dataDb.SaveChangesAsync(cancellationToken);

            return EntryResult(entry);
        }

        public async Task<ServiceResult<FinanceEntryDto>> UpdateEntry(int id, FinanceEntryUpdateDto data, CancellationToken cancellationToken)
        {
            if (!IsValidEntry(data.Name, data.BudgetDkk, data.ActualDkk) || data.Version < 1) return InvalidEntry();

            var entry = await dataDb.FinanceEntries.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entry == null) return new ServiceResult(ServiceOutcome.NotFound);
            if (entry.Version != data.Version) return VersionConflict();

            if (entry.ActivityId != data.ActivityId && !await ActivityExists(data.ActivityId, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende aktivitet.");
            }

            entry.Name = data.Name.Trim();
            entry.ActivityId = data.ActivityId;
            entry.BudgetDkk = data.BudgetDkk;
            entry.ActualDkk = data.ActualDkk;
            entry.Version++;

            return await SaveUpdate(cancellationToken) ? EntryResult(entry) : VersionConflict();
        }

        private async Task<bool> SaveUpdate(CancellationToken cancellationToken)
        {
            try
            {
                await dataDb.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                return false;
            }
        }

        private Task<bool> ActivityExists(int? id, CancellationToken cancellationToken)
        {
            return id is int activityId
                ? dataDb.Activities.AnyAsync(x => x.Id == activityId, cancellationToken)
                : Task.FromResult(true);
        }

        private static bool IsValidName(string name) =>
            !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= MaxNameLength;

        private static bool IsValidAmount(decimal? amount) =>
            amount is not decimal value || (value >= -MaxStoredAmountDkk && value <= MaxStoredAmountDkk && decimal.Round(value, 2) == value);

        private static bool IsValidEntry(string name, decimal? budgetDkk, decimal? actualDkk) =>
            IsValidName(name) && IsValidAmount(budgetDkk) && IsValidAmount(actualDkk);

        private static ServiceResult InvalidEntry() =>
            new(ServiceOutcome.Invalid, "Angiv et gyldigt navn, højst to decimaler pr. beløb og en version ved ændringer.");

        private static ServiceResult VersionConflict() =>
            new(ServiceOutcome.Conflict, "Posten eller kategorien er ændret. Hent den seneste version og prøv igen.");

        private static ServiceResult<FinanceCategoryDto> CategoryResult(FinanceCategory category) =>
            new(ServiceOutcome.Success, new FinanceCategoryDto
            {
                Id = category.Id,
                Kind = category.Kind,
                ParentId = category.ParentId,
                Name = category.Name,
                Version = category.Version,
            });

        private static ServiceResult<FinanceEntryDto> EntryResult(FinanceEntry entry) =>
            new(ServiceOutcome.Success, new FinanceEntryDto
            {
                Id = entry.Id,
                CategoryId = entry.CategoryId,
                ActivityId = entry.ActivityId,
                Name = entry.Name,
                BudgetDkk = entry.BudgetDkk,
                ActualDkk = entry.ActualDkk,
                Version = entry.Version,
            });
    }
}
