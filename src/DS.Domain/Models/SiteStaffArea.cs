namespace DS.Domain.Models
{
    public class SiteStaffArea : IAuditableEntity
    {
        public int PositionId { get; set; }
        public OrgPosition Position { get; set; }
        public string PublicName { get; set; }
        public int SortOrder { get; set; }
        public int? LogoFileId { get; set; }
        public StoredFile LogoFile { get; set; }
        public int? OpenSpots { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
