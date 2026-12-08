using DS.Application.Services.Site;
using DS.Backend.Areas.Site.Models;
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
        private const int NewsPageSize = 9;
        private const int LatestNewsCount = 3;

        [HttpGet("/")]
        public async Task<IActionResult> Index()
        {
            var latest = await sitePageService.GetLatestNews(LatestNewsCount);

            return View(latest);
        }

        [HttpGet("/nyt")]
        public async Task<IActionResult> News([FromQuery] int side = 1)
        {
            var news = await sitePageService.GetNews(side, NewsPageSize);

            return View(news);
        }

        [HttpGet("/nyt/{**slug}")]
        public async Task<IActionResult> NewsPost(string slug)
        {
            var post = await sitePageService.GetPublishedPage(slug, SitePageType.News);
            if (post == null) return PageNotFound();

            var model = new NewsPostViewModel
            {
                Post = post,
                Neighbours = await sitePageService.GetNewsNeighbours(post.Slug),
                More = await sitePageService.GetLatestNews(LatestNewsCount, post.Slug)
            };

            return View(model);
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
