namespace DS.Domain.Models
{
    public enum ParticipantPriceKind
    {
        FullWeek,
        HalfWeek,
        Day
    }

    public class ParticipantPrice : IAuditableEntity
    {
        public int Id { get; set; }
        public ParticipantPriceKind Kind { get; set; }
        public int AmountDkk { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
