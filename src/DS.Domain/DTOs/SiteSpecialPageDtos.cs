namespace DS.Domain.DTOs
{
    public class ParticipantPricesDto
    {
        public int? FullWeek { get; set; }
        public int? HalfWeek { get; set; }
        public int? Day { get; set; }
    }

    public class CatalogPublishDto
    {
        public bool? Published { get; set; }
    }

    public class PublicCatalogActivityDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Summary { get; set; }
        public string Description { get; set; }
        public Guid? ImagePublicId { get; set; }
        public List<string> Categories { get; set; } = [];
        public List<DateTime> TimeslotStarts { get; set; } = [];
    }
}
