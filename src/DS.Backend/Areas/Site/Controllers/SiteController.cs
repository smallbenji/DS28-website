using DS.Application.Services.Site;
using DS.Backend.Routing;
using DS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace DS.Backend.Areas.Site.Controllers
{
    [AllowAnonymous]
    [Area(HostRoutingConvention.SiteArea)]
    [OutputCache(PolicyName = SiteOutputCache.PolicyName)]
    public class SiteController(SitePageService sitePageService) : Controller
    {
        [HttpGet("/")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("{**path}", Order = int.MaxValue)]
        public async Task<IActionResult> ContentPage(string path)
        {
            var page = await sitePageService.GetPublishedPage(path, SitePageType.Page);
            if (page == null) return PageNotFound();

            return View(page);
        }

        private ViewResult PageNotFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;

            return View(nameof(PageNotFound));
        }
    }
}
