using DS.Application.Services.Site;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Areas.Site.Components
{
    public class SiteFooterLinksViewComponent(SitePageService sitePageService) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var publishedPaths = await sitePageService.GetPublishedPageSlugs(SiteNavigation.CmsPaths(SiteNavigation.FooterLinks));
            var links = SiteNavigation.FooterLinks
                .Where(link => SiteNavigation.IsAvailable(link, publishedPaths))
                .ToList();

            return View(links);
        }
    }
}
