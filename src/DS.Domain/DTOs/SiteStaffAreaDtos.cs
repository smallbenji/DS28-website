namespace DS.Domain.DTOs
{
    public class SiteStaffAreaDto
    {
        public int PositionId { get; set; }
        public string PublicName { get; set; }
        public int SortOrder { get; set; }
        public int? LogoFileId { get; set; }
        public Guid? LogoPublicId { get; set; }
        public int? OpenSpots { get; set; }
    }

    public class SiteStaffAreaUpsertDto
    {
        public string PublicName { get; set; }
        public int SortOrder { get; set; }
        public int? LogoFileId { get; set; }
        public int? OpenSpots { get; set; }
    }
}
