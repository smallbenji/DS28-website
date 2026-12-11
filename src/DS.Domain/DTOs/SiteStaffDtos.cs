using DS.Domain.Models;

namespace DS.Domain.DTOs
{
    public class SiteStaffCandidateDto
    {
        public string UserId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public ImageReferenceDto ProfilePicture { get; set; }
        public string PositionTitle { get; set; }
        public string AreaName { get; set; }
        public District? GroupDistrict { get; set; }
        public bool IsListed { get; set; }
        public string Title { get; set; }
        public District? District { get; set; }
        public int SortOrder { get; set; }
    }

    public class SiteStaffMemberUpsertDto
    {
        public string Title { get; set; }
        public District? District { get; set; }
        public int SortOrder { get; set; }
    }

    public class PublicStaffAreaDto
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public Guid? LogoPublicId { get; set; }
        public int? OpenSpots { get; set; }
        public List<PublicStaffMemberDto> Members { get; set; } = [];
    }

    public class PublicStaffMemberDto
    {
        public string Name { get; set; }
        public string Initials { get; set; }
        public string Title { get; set; }
        public District? District { get; set; }
        public Guid? PicturePublicId { get; set; }
    }
}
