using DS.Domain.DTOs;

namespace DS.Backend.Areas.Site.Models
{
    public class NewsPostViewModel
    {
        public PublishedSitePageDto Post { get; set; }
        public SiteNewsNeighboursDto Neighbours { get; set; }
        public List<SiteNewsItemDto> More { get; set; } = [];
    }
}
