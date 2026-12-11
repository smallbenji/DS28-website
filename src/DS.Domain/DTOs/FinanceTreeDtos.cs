using DS.Domain.Models;

namespace DS.Domain.DTOs
{
    public record FinanceCategoryDto(int Id, FinanceKind Kind, int? ParentId, string Name, long Version);
    public record FinanceEntryDto(int Id, int CategoryId, int? ActivityId, string Name, decimal? BudgetDkk, decimal? ActualDkk, long Version);
    public record FinanceTreeDto(IReadOnlyList<FinanceCategoryDto> Categories, IReadOnlyList<FinanceEntryDto> Entries);

    public record FinanceCategoryCreateDto(FinanceKind Kind, int? ParentId, string Name);
    public record FinanceCategoryUpdateDto(string Name, long Version);
    public record FinanceEntryCreateDto(int CategoryId, int? ActivityId, string Name, decimal? BudgetDkk, decimal? ActualDkk);
    public record FinanceEntryUpdateDto(int? ActivityId, string Name, decimal? BudgetDkk, decimal? ActualDkk, long Version);
}
