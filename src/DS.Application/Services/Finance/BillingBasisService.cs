using System.Linq.Expressions;
using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Finance
{
    public class BillingBasisService(IDataDbContext dataDb, ParticipantBillingService billingService)
    {
        private static readonly Expression<Func<BillingBasis, BillingBasisDto>> ToDto = basis => new BillingBasisDto
        {
            Id = basis.Id,
            GroupId = basis.GroupId,
            FullWeekCount = basis.FullWeekCount,
            HalfWeekCount = basis.HalfWeekCount,
            SingleDayScoutCount = basis.SingleDayScoutCount,
            SingleDayCount = basis.SingleDayCount,
            FullWeekPriceDkk = basis.FullWeekPriceDkk,
            HalfWeekPriceDkk = basis.HalfWeekPriceDkk,
            DayPriceDkk = basis.DayPriceDkk,
            TotalAmountDkk = basis.TotalAmountDkk,
            CreatedAt = basis.CreatedAt,
            CreatedByName = basis.CreatedBy == null ? null : (basis.CreatedBy.FirstName + " " + basis.CreatedBy.LastName).Trim()
        };

        public async Task<ParticipantBillingDto> GetBilling(CancellationToken cancellationToken = default)
        {
            var billing = await billingService.GetBilling(cancellationToken);
            var latest = await GetLatestBases(cancellationToken);
            var groups = billing.Groups.ToList();
            groups.AddRange(await GetGroupsWithoutScouts(latest.Keys.Except(groups.Select(group => group.GroupId)).ToList(), cancellationToken));

            foreach (var group in groups)
            {
                if (!latest.TryGetValue(group.GroupId, out var basis)) continue;

                group.LatestBasis = basis;
                group.Change = Compare(group, basis, billing.Prices);
            }

            billing.Groups = groups;

            return billing;
        }

        public async Task<List<BillingBasisDto>> GetHistory(int groupId, CancellationToken cancellationToken)
        {
            return await dataDb.BillingBases
                .AsNoTracking()
                .Where(basis => basis.GroupId == groupId)
                .OrderByDescending(basis => basis.Id)
                .Select(ToDto)
                .ToListAsync(cancellationToken);
        }

        public async Task<ServiceResult> Save(int groupId, BillingBasisCreateDto data, string userId, CancellationToken cancellationToken)
        {
            var billing = await GetBilling(cancellationToken);
            var group = billing.Groups.SingleOrDefault(line => line.GroupId == groupId);
            if (group == null) return new ServiceResult(ServiceOutcome.NotFound, "Gruppen har ingen tilmeldte spejdere og intet gemt grundlag.");
            if (group.ScoutsWithoutDays > 0) return new ServiceResult(ServiceOutcome.Invalid, "Fakturagrundlaget kan ikke gemmes, før alle gruppens spejdere har dage.");
            if (group.IsMissingPrice) return new ServiceResult(ServiceOutcome.Invalid, "Fakturagrundlaget kan ikke gemmes, før alle priser, gruppen bruger, er fastsat.");
            if (!MatchesShown(group, data)) return new ServiceResult(ServiceOutcome.Conflict, "Tilmeldingen eller priserne er ændret, siden siden blev hentet. Kontrollér de nye tal, og gem igen.");

            if (group.Change is { HasChanges: false }) return new ServiceResult(ServiceOutcome.Conflict, "Der er ingen ændringer siden det seneste fakturagrundlag.");

            dataDb.BillingBases.Add(new BillingBasis
            {
                GroupId = groupId,
                FullWeekCount = group.FullWeekCount,
                HalfWeekCount = group.HalfWeekCount,
                SingleDayScoutCount = group.SingleDayScoutCount,
                SingleDayCount = group.SingleDayCount,
                FullWeekPriceDkk = billing.Prices.FullWeek,
                HalfWeekPriceDkk = billing.Prices.HalfWeek,
                DayPriceDkk = billing.Prices.Day,
                TotalAmountDkk = group.TotalAmountDkk,
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            });
            await dataDb.SaveChangesAsync(cancellationToken);

            return new ServiceResult(ServiceOutcome.Success);
        }

        private static BillingChangeDto Compare(ParticipantBillingGroupDto group, BillingBasisDto basis, ParticipantPricesDto prices)
        {
            var change = new BillingChangeDto
            {
                FullWeekCount = group.FullWeekCount - basis.FullWeekCount,
                HalfWeekCount = group.HalfWeekCount - basis.HalfWeekCount,
                SingleDayScoutCount = group.SingleDayScoutCount - basis.SingleDayScoutCount,
                SingleDayCount = group.SingleDayCount - basis.SingleDayCount,
                AmountDkk = group.IsMissingPrice ? null : group.TotalAmountDkk - basis.TotalAmountDkk
            };
            change.HasChanges = change.FullWeekCount != 0
                || change.HalfWeekCount != 0
                || change.SingleDayScoutCount != 0
                || change.SingleDayCount != 0
                || change.AmountDkk != 0
                || group.ScoutsWithoutDays > 0
                || PriceChanged(group.FullWeekCount, prices.FullWeek, basis.FullWeekPriceDkk)
                || PriceChanged(group.HalfWeekCount, prices.HalfWeek, basis.HalfWeekPriceDkk)
                || PriceChanged(group.SingleDayCount, prices.Day, basis.DayPriceDkk);

            return change;
        }

        private static bool PriceChanged(int units, int? currentPrice, int? savedPrice)
        {
            return units > 0 && currentPrice != savedPrice;
        }

        private static bool MatchesShown(ParticipantBillingGroupDto group, BillingBasisCreateDto data)
        {
            return group.FullWeekCount == data.FullWeekCount
                && group.HalfWeekCount == data.HalfWeekCount
                && group.SingleDayScoutCount == data.SingleDayScoutCount
                && group.SingleDayCount == data.SingleDayCount
                && group.TotalAmountDkk == data.TotalAmountDkk;
        }

        private async Task<Dictionary<int, BillingBasisDto>> GetLatestBases(CancellationToken cancellationToken)
        {
            var latestIds = dataDb.BillingBases
                .GroupBy(basis => basis.GroupId)
                .Select(group => group.Max(basis => basis.Id));

            return await dataDb.BillingBases
                .AsNoTracking()
                .Where(basis => latestIds.Contains(basis.Id))
                .Select(ToDto)
                .ToDictionaryAsync(basis => basis.GroupId, cancellationToken);
        }

        private async Task<List<ParticipantBillingGroupDto>> GetGroupsWithoutScouts(List<int> groupIds, CancellationToken cancellationToken)
        {
            if (groupIds.Count == 0) return [];

            return await dataDb.Groups
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(group => groupIds.Contains(group.Id))
                .OrderBy(group => group.Name)
                .ThenBy(group => group.Id)
                .Select(group => new ParticipantBillingGroupDto
                {
                    GroupId = group.Id,
                    GroupName = group.Name,
                    District = group.District,
                    IsDeleted = group.DeletedAt != null,
                    FullWeekAmountDkk = 0,
                    HalfWeekAmountDkk = 0,
                    SingleDayAmountDkk = 0
                })
                .ToListAsync(cancellationToken);
        }
    }
}
