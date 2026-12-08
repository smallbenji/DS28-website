using DS.Application.Services.Site;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Areas.Site.Components
{
    public class SiteMenuViewComponent(SitePageService sitePageService) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var items = await sitePageService.GetMenu();

            return View(items);
        }
    }
}
