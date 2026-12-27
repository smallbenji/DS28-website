using DS.Application.Data;
using DS.Application.Services.Materials;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Finance
{
    public class FinanceTreeService(IDataDbContext dataDb, ParticipantBillingService billingService, MaterialReservationService reservationService)
    {
        private const int MaxNameLength = 160;
        private const decimal MaxStoredAmountDkk = 999_999_999_999.99m;
        private const string ParticipantPaymentActualMessage = "Modtaget deltagerbetaling kan ikke tastes, før kilden til betalingsbekræftelser er aftalt.";

        public async Task<FinanceTreeDto> GetTree(CancellationToken cancellationToken)
        {
            var entries = await dataDb.FinanceEntries.AsNoTracking().OrderBy(x => x.Id).ToListAsync(cancellationToken);
            var participantPayment = entries.Any(x => x.IsParticipantPayment)
                ? await GetParticipantPaymentTotals(cancellationToken)
                : null;
            var reservations = await reservationService.GetReservations(cancellationToken);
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

            return new FinanceTreeDto
            {
                Categories = categories,
                Entries = entries.Select(entry => ToEntryDto(entry, participantPayment, reservations.GetValueOrDefault(entry.Id))).ToList(),
            };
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
            if (data.IsParticipantPayment && data.ActualDkk != null) return new ServiceResult(ServiceOutcome.Invalid, ParticipantPaymentActualMessage);

            var categoryKind = await dataDb.FinanceCategories
                .Where(x => x.Id == data.CategoryId)
                .Select(x => (FinanceKind?)x.Kind)
                .SingleOrDefaultAsync(cancellationToken);
            if (categoryKind == null) return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende kategori.");

            if (!await ActivityExists(data.ActivityId, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende aktivitet.");
            }

            if (data.IsParticipantPayment)
            {
                if (categoryKind != FinanceKind.Income)
                {
                    return new ServiceResult(ServiceOutcome.Invalid, "Deltagerbetaling skal ligge under indtægter.");
                }

                if (await dataDb.FinanceEntries.AnyAsync(x => x.IsParticipantPayment, cancellationToken)) return ParticipantPaymentExists();
            }

            var entry = new FinanceEntry
            {
                CategoryId = data.CategoryId,
                ActivityId = data.ActivityId,
                Name = data.Name.Trim(),
                BudgetDkk = data.BudgetDkk,
                ActualDkk = data.ActualDkk,
                IsParticipantPayment = data.IsParticipantPayment,
            };

            dataDb.FinanceEntries.Add(entry);
            try
            {
                await dataDb.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException) when (data.IsParticipantPayment)
            {
                return ParticipantPaymentExists();
            }

            return await EntryResult(entry, cancellationToken);
        }

        public async Task<ServiceResult<FinanceEntryDto>> UpdateEntry(int id, FinanceEntryUpdateDto data, CancellationToken cancellationToken)
        {
            if (!IsValidEntry(data.Name, data.BudgetDkk, data.ActualDkk) || data.Version < 1) return InvalidEntry();

            var entry = await dataDb.FinanceEntries.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (entry == null) return new ServiceResult(ServiceOutcome.NotFound);
            if (entry.Version != data.Version) return VersionConflict();
            if (entry.IsParticipantPayment && data.ActualDkk != null) return new ServiceResult(ServiceOutcome.Invalid, ParticipantPaymentActualMessage);

            if (entry.ActivityId != data.ActivityId && !await ActivityExists(data.ActivityId, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende aktivitet.");
            }

            entry.Name = data.Name.Trim();
            entry.ActivityId = data.ActivityId;
            entry.BudgetDkk = data.BudgetDkk;
            entry.ActualDkk = data.ActualDkk;
            entry.Version++;

            return await SaveUpdate(cancellationToken) ? await EntryResult(entry, cancellationToken) : VersionConflict();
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

        private async Task<ParticipantBillingLineDto> GetParticipantPaymentTotals(CancellationToken cancellationToken)
        {
            var billing = await billingService.GetBilling(cancellationToken);

            return billing.Totals;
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

        private static ServiceResult ParticipantPaymentExists() =>
            new(ServiceOutcome.Conflict, "Der findes allerede en post med deltagerbetaling.");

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

        private async Task<ServiceResult<FinanceEntryDto>> EntryResult(FinanceEntry entry, CancellationToken cancellationToken)
        {
            var participantPayment = entry.IsParticipantPayment ? await GetParticipantPaymentTotals(cancellationToken) : null;
            var reservations = await reservationService.GetReservations(cancellationToken);

            return new(ServiceOutcome.Success, ToEntryDto(entry, participantPayment, reservations.GetValueOrDefault(entry.Id)));
        }

        private static FinanceEntryDto ToEntryDto(FinanceEntry entry, ParticipantBillingLineDto participantPayment, MaterialReservation reservation)
        {
            var isParticipantPayment = entry.IsParticipantPayment && participantPayment != null;

            return new FinanceEntryDto
            {
                Id = entry.Id,
                CategoryId = entry.CategoryId,
                ActivityId = entry.ActivityId,
                Name = entry.Name,
                BudgetDkk = entry.BudgetDkk,
                ExpectedDkk = isParticipantPayment ? participantPayment.TotalAmountDkk : null,
                ActualDkk = entry.ActualDkk,
                ParticipantPayment = isParticipantPayment
                    ? new FinanceParticipantPaymentDto
                    {
                        IsMissingPrice = participantPayment.IsMissingPrice,
                        ScoutsWithoutDays = participantPayment.ScoutsWithoutDays,
                    }
                    : null,
                Reservation = reservation == null
                    ? null
                    : new FinanceReservationDto
                    {
                        AmountDkk = reservation.AmountDkk,
                        OrderCount = reservation.OrderCount,
                        HasMissingPrice = reservation.HasMissingPrice,
                    },
                Version = entry.Version,
            };
        }
    }
}
