using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Materials
{
    public class MaterialOrderService(IDataDbContext dataDb, MaterialReservationService reservationService)
    {
        private const int MaxQuantity = 100_000;
        private const int MaxReasonLength = 500;

        public async Task<List<MaterialOrderDto>> GetOrders(CancellationToken cancellationToken)
        {
            var requests = await dataDb.MaterialRequests
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(request => request.Activity)
                .Include(request => request.Material)
                .Where(request => request.DeletedAt == null)
                .OrderByDescending(request => request.Id)
                .ToListAsync(cancellationToken);

            var entryNames = await dataDb.FinanceEntries
                .AsNoTracking()
                .ToDictionaryAsync(entry => entry.Id, entry => entry.Name, cancellationToken);
            var userIds = requests
                .SelectMany(request => new[] { request.CreatedByUserId, request.StatusChangedByUserId })
                .Where(id => id != null)
                .Distinct()
                .ToList();
            var userNames = await dataDb.Users
                .AsNoTracking()
                .Where(user => userIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => (user.FirstName + " " + user.LastName).Trim(), cancellationToken);

            return requests.Select(request => ToDto(request, entryNames, userNames)).ToList();
        }

        public async Task<MaterialOrderOptionsDto> GetOptions(CancellationToken cancellationToken)
        {
            var categories = await dataDb.FinanceCategories
                .AsNoTracking()
                .Where(category => category.Kind == FinanceKind.Expense)
                .ToDictionaryAsync(category => category.Id, cancellationToken);
            var entries = await dataDb.FinanceEntries
                .AsNoTracking()
                .Where(entry => categories.Keys.Contains(entry.CategoryId))
                .ToListAsync(cancellationToken);
            var reservations = await reservationService.GetReservations(cancellationToken);

            return new MaterialOrderOptionsDto
            {
                Activities = await dataDb.Activities
                    .AsNoTracking()
                    .OrderBy(activity => activity.Name)
                    .Select(activity => new MaterialOrderActivityDto { Id = activity.Id, Name = activity.Name })
                    .ToListAsync(cancellationToken),
                Materials = await dataDb.Materials
                    .AsNoTracking()
                    .OrderBy(material => material.Name)
                    .Select(material => new MaterialOrderMaterialDto
                    {
                        Id = material.Id,
                        Name = material.Name,
                        Unit = material.Unit,
                        PriceDkk = material.Price
                    })
                    .ToListAsync(cancellationToken),
                Entries = entries
                    .Select(entry => new MaterialOrderEntryDto
                    {
                        Id = entry.Id,
                        Name = $"{CategoryPath(entry.CategoryId, categories)} / {entry.Name}",
                        AvailableDkk = entry.BudgetDkk - (reservations.GetValueOrDefault(entry.Id)?.AmountDkk ?? 0) - (entry.ActualDkk ?? 0)
                    })
                    .OrderBy(entry => entry.Name)
                    .ToList()
            };
        }

        public async Task<ServiceResult> Create(MaterialOrderCreateDto data, string userId, CancellationToken cancellationToken)
        {
            if (!IsValidQuantity(data.Quantity)) return InvalidQuantity();
            if (!await dataDb.Activities.AnyAsync(activity => activity.Id == data.ActivityId, cancellationToken))
            {
                return new ServiceResult(ServiceOutcome.Invalid, "Vælg en eksisterende aktivitet.");
            }

            var material = await dataDb.Materials.SingleOrDefaultAsync(x => x.Id == data.MaterialId, cancellationToken);
            if (material == null) return new ServiceResult(ServiceOutcome.Invalid, "Vælg en vare fra kataloget.");
            if (!await IsExpenseEntry(data.FinanceEntryId, cancellationToken)) return InvalidEntry();

            dataDb.MaterialRequests.Add(new MaterialRequest
            {
                ActivityId = data.ActivityId,
                MaterialId = material.Id,
                Title = material.Name,
                Quantity = data.Quantity,
                FinanceEntryId = data.FinanceEntryId,
                Status = MaterialRequestStatus.Pending,
                CreatedByUserId = userId
            });
            await dataDb.SaveChangesAsync(cancellationToken);

            return new ServiceResult(ServiceOutcome.Success);
        }

        public async Task<ServiceResult> Update(int id, MaterialOrderUpdateDto data, CancellationToken cancellationToken)
        {
            if (!IsValidQuantity(data.Quantity)) return InvalidQuantity();

            var order = await dataDb.MaterialRequests.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (order == null) return new ServiceResult(ServiceOutcome.NotFound);
            if (!CanChange(order)) return Locked();
            if (order.Status == MaterialRequestStatus.Approved && data.FinanceEntryId == null) return MissingEntry();
            if (!await IsExpenseEntry(data.FinanceEntryId, cancellationToken)) return InvalidEntry();

            order.Quantity = data.Quantity;
            order.FinanceEntryId = data.FinanceEntryId;
            await dataDb.SaveChangesAsync(cancellationToken);

            return new ServiceResult(ServiceOutcome.Success);
        }

        public async Task<ServiceResult> Place(int id, string userId, CancellationToken cancellationToken)
        {
            var order = await dataDb.MaterialRequests.Include(x => x.Material).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (order == null) return new ServiceResult(ServiceOutcome.NotFound);
            if (GetState(order) != MaterialOrderState.Draft) return new ServiceResult(ServiceOutcome.Conflict, "Kun en kladde kan afgives.");
            if (order.Material == null) return new ServiceResult(ServiceOutcome.Invalid, "Ønsket skal kobles til en vare i kataloget, før det kan afgives.");
            if (order.FinanceEntryId == null) return MissingEntry();

            var now = DateTime.UtcNow;
            order.Status = MaterialRequestStatus.Approved;
            order.Source = MaterialSource.Purchase;
            order.LineStatus = MaterialLineStatus.Approved;
            order.ReviewedAt = now;
            order.ReviewedByUserId = userId;
            order.StatusChangedAt = now;
            order.StatusChangedByUserId = userId;
            await dataDb.SaveChangesAsync(cancellationToken);

            return new ServiceResult(ServiceOutcome.Success);
        }

        public async Task<ServiceResult> Cancel(int id, MaterialOrderCancelDto data, string userId, CancellationToken cancellationToken)
        {
            var reason = data.Reason?.Trim();
            if (string.IsNullOrEmpty(reason) || reason.Length > MaxReasonLength)
            {
                return new ServiceResult(ServiceOutcome.Invalid, $"Skriv en begrundelse på højst {MaxReasonLength} tegn.");
            }

            var order = await dataDb.MaterialRequests.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (order == null) return new ServiceResult(ServiceOutcome.NotFound);
            if (!CanChange(order)) return Locked();

            order.Status = MaterialRequestStatus.Rejected;
            order.RejectionReason = reason;
            order.LineStatus = null;
            order.StatusChangedAt = DateTime.UtcNow;
            order.StatusChangedByUserId = userId;
            await dataDb.SaveChangesAsync(cancellationToken);

            return new ServiceResult(ServiceOutcome.Success);
        }

        private async Task<bool> IsExpenseEntry(int? id, CancellationToken cancellationToken)
        {
            if (id == null) return true;

            return await dataDb.FinanceEntries.AnyAsync(entry => entry.Id == id
                && dataDb.FinanceCategories.Any(category => category.Id == entry.CategoryId && category.Kind == FinanceKind.Expense), cancellationToken);
        }

        private static string CategoryPath(int id, Dictionary<int, FinanceCategory> categories)
        {
            var category = categories[id];

            return category.ParentId is int parentId ? $"{CategoryPath(parentId, categories)} / {category.Name}" : category.Name;
        }

        private static MaterialOrderState GetState(MaterialRequest request)
        {
            return request.Status switch
            {
                MaterialRequestStatus.Approved => MaterialOrderState.Placed,
                MaterialRequestStatus.Rejected => MaterialOrderState.Cancelled,
                _ => MaterialOrderState.Draft
            };
        }

        private static bool CanChange(MaterialRequest request)
        {
            return GetState(request) == MaterialOrderState.Draft || request.LineStatus == MaterialLineStatus.Approved;
        }

        private static MaterialOrderDto ToDto(MaterialRequest request, Dictionary<int, string> entryNames, Dictionary<string, string> userNames)
        {
            var amount = request.Material?.Price * request.Quantity;
            var isReserved = request.Status == MaterialRequestStatus.Approved
                && request.Source == MaterialSource.Purchase
                && request.FinanceEntryId != null;

            return new MaterialOrderDto
            {
                Id = request.Id,
                ActivityName = request.Activity.Name,
                MaterialId = request.MaterialId,
                MaterialName = request.Material?.Name ?? request.Title,
                Unit = request.Material?.Unit,
                Quantity = request.Quantity,
                UnitPriceDkk = request.Material?.Price,
                AmountDkk = amount,
                ReservedDkk = isReserved ? amount ?? 0 : 0,
                FinanceEntryId = request.FinanceEntryId,
                FinanceEntryName = request.FinanceEntryId is int entryId ? entryNames.GetValueOrDefault(entryId) : null,
                State = GetState(request),
                CanChange = CanChange(request),
                CancelReason = request.Status == MaterialRequestStatus.Rejected ? request.RejectionReason : null,
                CreatedAt = request.CreatedAt,
                CreatedByName = request.CreatedByUserId == null ? null : userNames.GetValueOrDefault(request.CreatedByUserId),
                StatusChangedAt = request.StatusChangedAt,
                StatusChangedByName = request.StatusChangedByUserId == null ? null : userNames.GetValueOrDefault(request.StatusChangedByUserId)
            };
        }

        private static bool IsValidQuantity(int quantity)
        {
            return quantity is > 0 and <= MaxQuantity;
        }

        private static ServiceResult InvalidQuantity()
        {
            return new ServiceResult(ServiceOutcome.Invalid, $"Antal skal være mellem 1 og {MaxQuantity}.");
        }

        private static ServiceResult InvalidEntry()
        {
            return new ServiceResult(ServiceOutcome.Invalid, "Vælg en budgetpost under udgifter.");
        }

        private static ServiceResult MissingEntry()
        {
            return new ServiceResult(ServiceOutcome.Invalid, "En afgivet bestilling skal have en budgetpost.");
        }

        private static ServiceResult Locked()
        {
            return new ServiceResult(ServiceOutcome.Conflict, "Bestillingen er annulleret eller allerede skaffet og kan ikke ændres.");
        }
    }
}
