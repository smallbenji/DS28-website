namespace DS.Domain.Models
{
    public class SiteProgramDay : IAuditableEntity
    {
        public int CampDayId { get; set; }
        public CampDay CampDay { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsPublished { get; set; }
        public List<SiteProgramItem> Items { get; set; } = [];

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SiteProgramItem
    {
        public int Id { get; set; }
        public int CampDayId { get; set; }
        public TimeOnly StartTime { get; set; }
        public string Title { get; set; }
        public string Description { get; set; } = "";
        public string Icon { get; set; }
        public bool IsLeadersOnly { get; set; }
    }
}
