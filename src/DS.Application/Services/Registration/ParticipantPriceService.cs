using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Registration
{
    public class ParticipantPriceService(IDataDbContext dataDb)
    {
        private const int MaxAmount = 100_000;

        public async Task<ParticipantPricesDto> GetPrices()
        {
            var prices = await dataDb.ParticipantPrices
                .AsNoTracking()
                .ToDictionaryAsync(price => price.Kind, price => price.AmountDkk);

            return new ParticipantPricesDto
            {
                FullWeek = prices.TryGetValue(ParticipantPriceKind.FullWeek, out var fullWeek) ? fullWeek : null,
                HalfWeek = prices.TryGetValue(ParticipantPriceKind.HalfWeek, out var halfWeek) ? halfWeek : null,
                Day = prices.TryGetValue(ParticipantPriceKind.Day, out var day) ? day : null
            };
        }

        public async Task<ServiceResult<ParticipantPricesDto>> UpdatePrices(ParticipantPricesDto data)
        {
            if (data == null) return new ServiceResult(ServiceOutcome.Invalid, "Angiv priserne.");

            var amounts = new Dictionary<ParticipantPriceKind, int?>
            {
                [ParticipantPriceKind.FullWeek] = data.FullWeek,
                [ParticipantPriceKind.HalfWeek] = data.HalfWeek,
                [ParticipantPriceKind.Day] = data.Day
            };
            if (amounts.Values.Any(amount => amount < 0 || amount > MaxAmount))
            {
                return new ServiceResult(ServiceOutcome.Invalid, $"Priserne skal være mellem 0 og {MaxAmount:N0} kr.");
            }

            var existing = await dataDb.ParticipantPrices.ToListAsync();
            foreach (var (kind, amount) in amounts)
            {
                var price = existing.SingleOrDefault(candidate => candidate.Kind == kind);
                if (amount == null)
                {
                    if (price != null) dataDb.ParticipantPrices.Remove(price);
                }
                else if (price == null)
                {
                    dataDb.ParticipantPrices.Add(new ParticipantPrice { Kind = kind, AmountDkk = amount.Value });
                }
                else
                {
                    price.AmountDkk = amount.Value;
                }
            }

            await dataDb.SaveChangesAsync();

            return new ServiceResult<ParticipantPricesDto>(ServiceOutcome.Success, await GetPrices());
        }
    }
}
