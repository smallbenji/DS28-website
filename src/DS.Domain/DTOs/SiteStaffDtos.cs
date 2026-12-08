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
}
