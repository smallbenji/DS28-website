using DS.Domain.Models;

namespace DS.Domain.DTOs
{
    public class FinanceCategoryDto
    {
        public int Id { get; set; }
        public FinanceKind Kind { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; }
        public long Version { get; set; }
    }

    public class FinanceEntryDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public int? ActivityId { get; set; }
        public string Name { get; set; }
        public decimal? BudgetDkk { get; set; }
        public decimal? ExpectedDkk { get; set; }
        public decimal? ActualDkk { get; set; }
        public FinanceParticipantPaymentDto ParticipantPayment { get; set; }
        public FinanceReservationDto Reservation { get; set; }
        public long Version { get; set; }
    }

    public class FinanceParticipantPaymentDto
    {
        public bool IsMissingPrice { get; set; }
        public int ScoutsWithoutDays { get; set; }
    }

    public class FinanceReservationDto
    {
        public decimal AmountDkk { get; set; }
        public int OrderCount { get; set; }
        public bool HasMissingPrice { get; set; }
    }

    public class FinanceTreeDto
    {
        public IReadOnlyList<FinanceCategoryDto> Categories { get; set; } = [];
        public IReadOnlyList<FinanceEntryDto> Entries { get; set; } = [];
    }

    public class FinanceCategoryCreateDto
    {
        public FinanceKind Kind { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; }
    }

    public class FinanceCategoryUpdateDto
    {
        public string Name { get; set; }
        public long Version { get; set; }
    }

    public class FinanceEntryCreateDto
    {
        public int CategoryId { get; set; }
        public int? ActivityId { get; set; }
        public string Name { get; set; }
        public decimal? BudgetDkk { get; set; }
        public decimal? ActualDkk { get; set; }
        public bool IsParticipantPayment { get; set; }
    }

    public class FinanceEntryUpdateDto
    {
        public int? ActivityId { get; set; }
        public string Name { get; set; }
        public decimal? BudgetDkk { get; set; }
        public decimal? ActualDkk { get; set; }
        public long Version { get; set; }
    }

}
