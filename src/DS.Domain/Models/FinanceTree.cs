using System.Text.Json.Serialization;

namespace DS.Domain.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter<FinanceKind>))]
    public enum FinanceKind
    {
        Income = 1,
        Expense = 2,
    }

    public class FinanceCategory
    {
        public int Id { get; set; }
        public FinanceKind Kind { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; }
        public long Version { get; set; } = 1;
    }

    public class FinanceEntry
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public int? ActivityId { get; set; }
        public string Name { get; set; }
        public decimal? BudgetDkk { get; set; }
        public decimal? ActualDkk { get; set; }
        public bool IsParticipantPayment { get; set; }
        public long Version { get; set; } = 1;
    }
}
