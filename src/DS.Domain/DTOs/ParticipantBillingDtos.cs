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
    }

    public class ParticipantBillingDto
    {
        public ParticipantPricesDto Prices { get; set; }
        public IReadOnlyList<ParticipantBillingGroupDto> Groups { get; set; } = [];
        public ParticipantBillingLineDto Totals { get; set; }
    }
}
