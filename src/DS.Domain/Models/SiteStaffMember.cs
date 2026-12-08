namespace DS.Domain.Models
{
    public class SiteStaffMember : IAuditableEntity
    {
        public string UserId { get; set; }
        public User User { get; set; }
        public string Title { get; set; }
        public District? District { get; set; }
        public int SortOrder { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
