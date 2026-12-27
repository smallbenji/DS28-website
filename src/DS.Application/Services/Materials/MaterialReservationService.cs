using DS.Application.Data;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Materials
{
    public record MaterialReservation(decimal AmountDkk, int OrderCount, bool HasMissingPrice);

    public class MaterialReservationService(IDataDbContext dataDb)
    {
        public async Task<Dictionary<int, MaterialReservation>> GetReservations(CancellationToken cancellationToken)
        {
            var reservations = await dataDb.MaterialRequests
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(request => request.DeletedAt == null
                    && request.FinanceEntryId != null
                    && request.Status == MaterialRequestStatus.Approved
                    && request.Source == MaterialSource.Purchase)
                .GroupBy(request => request.FinanceEntryId.Value)
                .Select(orders => new
                {
                    EntryId = orders.Key,
                    Amount = orders.Sum(order => order.Quantity * order.Material.Price),
                    Count = orders.Count(),
                    MissingPrices = orders.Count(order => order.Material.Price == 0)
                })
                .ToListAsync(cancellationToken);

            return reservations.ToDictionary(row => row.EntryId, row => new MaterialReservation(row.Amount, row.Count, row.MissingPrices > 0));
        }
    }
}
