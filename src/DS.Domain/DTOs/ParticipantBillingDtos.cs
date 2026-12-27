using DS.Domain.Models;

namespace DS.Domain.DTOs
{
    public class ParticipantBillingLineDto
    {
        public int FullWeekCount { get; set; }
        public int HalfWeekCount { get; set; }
        public int SingleDayScoutCount { get; set; }
        public int SingleDayCount { get; set; }
        public long? FullWeekAmountDkk { get; set; }
        public long? HalfWeekAmountDkk { get; set; }
        public long? SingleDayAmountDkk { get; set; }
        public long TotalAmountDkk { get; set; }
        public bool IsMissingPrice { get; set; }
        public int ScoutsWithoutDays { get; set; }
    }

    public class ParticipantBillingGroupDto : ParticipantBillingLineDto
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public District District { get; set; }
        public bool IsDeleted { get; set; }
        public BillingBasisDto LatestBasis { get; set; }
        public BillingChangeDto Change { get; set; }
    }

    public class BillingChangeDto
    {
        public bool HasChanges { get; set; }
        public int FullWeekCount { get; set; }
        public int HalfWeekCount { get; set; }
        public int SingleDayScoutCount { get; set; }
        public int SingleDayCount { get; set; }
        public long? AmountDkk { get; set; }
    }

    public class BillingBasisDto
    {
        public int Id { get; set; }
        public int GroupId { get; set; }
        public int FullWeekCount { get; set; }
        public int HalfWeekCount { get; set; }
        public int SingleDayScoutCount { get; set; }
        public int SingleDayCount { get; set; }
        public int? FullWeekPriceDkk { get; set; }
        public int? HalfWeekPriceDkk { get; set; }
        public int? DayPriceDkk { get; set; }
        public long TotalAmountDkk { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedByName { get; set; }
    }

    public class BillingBasisCreateDto
    {
        public int FullWeekCount { get; set; }
        public int HalfWeekCount { get; set; }
        public int SingleDayScoutCount { get; set; }
        public int SingleDayCount { get; set; }
        public long TotalAmountDkk { get; set; }
    }

    public class ParticipantBillingDto
    {
        public ParticipantPricesDto Prices { get; set; }
        public IReadOnlyList<ParticipantBillingGroupDto> Groups { get; set; } = [];
        public ParticipantBillingLineDto Totals { get; set; }
    }
}
