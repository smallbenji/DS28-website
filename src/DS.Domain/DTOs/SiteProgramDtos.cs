namespace DS.Domain.DTOs
{
    public class SiteProgramDayDto
    {
        public int CampDayId { get; set; }
        public DateOnly Date { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsPublished { get; set; }
        public List<SiteProgramItemDto> Items { get; set; } = [];
    }

    public class SiteProgramDayUpsertDto
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsPublished { get; set; }
        public List<SiteProgramItemDto> Items { get; set; }
    }

    public class SiteProgramItemDto
    {
        public string StartTime { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
        public bool IsLeadersOnly { get; set; }
    }
}
