using DS.Domain.Models;

namespace DS.Domain.DTOs
{
    public class SitePageListItemDto
    {
        public int Id { get; set; }
        public string Slug { get; set; }
        public SitePageType Type { get; set; }
        public string Title { get; set; }
        public SitePageStatus Status { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int? MenuOrder { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SitePageDto : SitePageListItemDto
    {
        public string Summary { get; set; }
        public string BodyHtml { get; set; }
        public int? HeroImageFileId { get; set; }
        public Guid? HeroImagePublicId { get; set; }
        public string SeoDescription { get; set; }
    }

    public class SitePageUpsertDto
    {
        public string Slug { get; set; }
        public SitePageType? Type { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string BodyHtml { get; set; }
        public int? HeroImageFileId { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int? MenuOrder { get; set; }
        public string SeoDescription { get; set; }
    }

    public class SiteNewsItemDto
    {
        public string Slug { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public DateTime? PublishedAt { get; set; }
        public Guid? HeroImagePublicId { get; set; }
    }

    public class SiteNewsPageDto
    {
        public List<SiteNewsItemDto> Items { get; set; } = [];
        public int Page { get; set; }
        public int PageCount { get; set; }
    }

    public class SiteNewsNeighboursDto
    {
        public SiteNewsItemDto Older { get; set; }
        public SiteNewsItemDto Newer { get; set; }
    }

    public class SiteMenuItemDto
    {
        public string Title { get; set; }
        public string Slug { get; set; }
    }

    public class PublishedSitePageDto
    {
        public string Slug { get; set; }
        public SitePageType Type { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string BodyHtml { get; set; }
        public Guid? HeroImagePublicId { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string SeoDescription { get; set; }
    }
}
