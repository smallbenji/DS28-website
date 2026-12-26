using DS.Application.Data;
using DS.Application.Services.Registration;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Finance
{
    public class ParticipantBillingService(IDataDbContext dataDb, ParticipantPriceService priceService)
    {
        public async Task<ParticipantBillingDto> GetBilling(CancellationToken cancellationToken = default)
        {
            var prices = await priceService.GetPrices();
            var periods = await GetCampPeriods(cancellationToken);
            var groups = await dataDb.Groups
                .AsNoTracking()
                .AsSplitQuery()
                .Where(group => group.Scouts.Any())
                .OrderBy(group => group.Name)
                .ThenBy(group => group.Id)
                .Select(group => new
                {
                    group.Id,
                    group.Name,
                    group.District,
                    ScoutDays = group.Scouts
                        .Select(scout => scout.CampDays.Select(day => day.CampDayId).ToList())
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            var lines = groups
                .Select(group =>
                {
                    var line = new ParticipantBillingGroupDto
                    {
                        GroupId = group.Id,
                        GroupName = group.Name,
                        District = group.District
                    };
                    foreach (var days in group.ScoutDays) Count(line, days, periods);
                    ApplyPrices(line, prices);

                    return line;
                })
                .ToList();

            var totals = new ParticipantBillingLineDto
            {
                FullWeekCount = lines.Sum(line => line.FullWeekCount),
                HalfWeekCount = lines.Sum(line => line.HalfWeekCount),
                SingleDayScoutCount = lines.Sum(line => line.SingleDayScoutCount),
                SingleDayCount = lines.Sum(line => line.SingleDayCount),
                ScoutsWithoutDays = lines.Sum(line => line.ScoutsWithoutDays)
            };
            ApplyPrices(totals, prices);

            return new ParticipantBillingDto
            {
                Prices = prices,
                Groups = lines,
                Totals = totals
            };
        }

        private async Task<CampPeriods> GetCampPeriods(CancellationToken cancellationToken)
        {
            var campDays = await dataDb.CampDays
                .AsNoTracking()
                .Select(day => new { day.Id, day.Half })
                .ToListAsync(cancellationToken);

            return new CampPeriods(
                campDays.Select(day => day.Id).ToHashSet(),
                campDays.Where(day => day.Half != CampHalf.Second).Select(day => day.Id).ToHashSet(),
                campDays.Where(day => day.Half != CampHalf.First).Select(day => day.Id).ToHashSet());
        }

        private static void Count(ParticipantBillingLineDto line, IReadOnlyCollection<int> dayIds, CampPeriods periods)
        {
            if (dayIds.Count == 0)
            {
                line.ScoutsWithoutDays++;
                return;
            }

            if (SameDays(periods.WholeWeek, dayIds))
            {
                line.FullWeekCount++;
            }
            else if (SameDays(periods.FirstHalf, dayIds) || SameDays(periods.SecondHalf, dayIds))
            {
                line.HalfWeekCount++;
            }
            else
            {
                line.SingleDayScoutCount++;
                line.SingleDayCount += dayIds.Count;
            }
        }

        private static bool SameDays(HashSet<int> period, IReadOnlyCollection<int> dayIds)
        {
            return period.Count > 0 && period.SetEquals(dayIds);
        }

        private static void ApplyPrices(ParticipantBillingLineDto line, ParticipantPricesDto prices)
        {
            line.FullWeekAmountDkk = Amount(line.FullWeekCount, prices.FullWeek);
            line.HalfWeekAmountDkk = Amount(line.HalfWeekCount, prices.HalfWeek);
            line.SingleDayAmountDkk = Amount(line.SingleDayCount, prices.Day);

            long?[] amounts = [line.FullWeekAmountDkk, line.HalfWeekAmountDkk, line.SingleDayAmountDkk];
            line.IsMissingPrice = amounts.Any(amount => amount == null);
            line.TotalAmountDkk = amounts.Sum(amount => amount ?? 0);
        }

        private static long? Amount(int units, int? price)
        {
            if (units == 0) return 0;

            return units * (long?)price;
        }

        private sealed record CampPeriods(HashSet<int> WholeWeek, HashSet<int> FirstHalf, HashSet<int> SecondHalf);
    }
}
