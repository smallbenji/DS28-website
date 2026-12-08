using DS.Backend.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Areas.Site.Controllers
{
    [AllowAnonymous]
    [Area(HostRoutingConvention.SiteArea)]
    public class SiteController : Controller
    {
        [HttpGet("/")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet("{**path}", Order = int.MaxValue)]
        public IActionResult PageNotFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;

            return View();
        }
    }
}
