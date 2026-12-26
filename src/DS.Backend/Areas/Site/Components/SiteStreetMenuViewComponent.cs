using DS.Application.Services.Site;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Areas.Site.Components
{
    public class SiteStreetMenuViewComponent(SitePageService sitePageService) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var fixedPaths = SiteNavigation.MenuItems.Select(item => item.Path).ToHashSet();
            var pages = await sitePageService.GetMenu();
            var items = SiteNavigation.MenuItems
                .Concat(pages
                    .Where(page => !fixedPaths.Contains(page.Slug) && !SiteNavigation.IsUnderPracticalInfo(page.Slug))
                    .Select(page => new SiteMenuItem(page.Title, page.Slug)))
                .ToList();

            return View(items);
        }
    }
}
