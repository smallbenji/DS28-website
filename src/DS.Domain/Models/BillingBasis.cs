namespace DS.Domain.Models
{
    public class BillingBasis
    {
        public int Id { get; init; }
        public int GroupId { get; init; }
        public Group Group { get; init; }
        public int FullWeekCount { get; init; }
        public int HalfWeekCount { get; init; }
        public int SingleDayScoutCount { get; init; }
        public int SingleDayCount { get; init; }
        public int? FullWeekPriceDkk { get; init; }
        public int? HalfWeekPriceDkk { get; init; }
        public int? DayPriceDkk { get; init; }
        public long TotalAmountDkk { get; init; }
        public string CreatedByUserId { get; init; }
        public User CreatedBy { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
