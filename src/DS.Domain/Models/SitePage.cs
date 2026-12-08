namespace DS.Domain.Models
{
    public enum SitePageType
    {
        Page,
        News
    }

    public enum SitePageStatus
    {
        Draft,
        Published
    }

    public class SitePage : IAuditableEntity, ISoftDeleteable
    {
        public int Id { get; set; }
        public string Slug { get; set; }
        public SitePageType Type { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string BodyHtml { get; set; } = "";
        public int? HeroImageFileId { get; set; }
        public StoredFile HeroImageFile { get; set; }
        public SitePageStatus Status { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int? MenuOrder { get; set; }
        public string SeoDescription { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
    }

    public class SiteRedirect : IAuditableEntity
    {
        public int Id { get; set; }
        public string FromPath { get; set; }
        public string ToPath { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
