using DS.Application.Services.Files;
using DS.Application.Services.Registration;
using DS.Application.Services.Site;
using DS.Backend.Areas.Site.Models;
using DS.Backend.Routing;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace DS.Backend.Areas.Site.Controllers
{
    [AllowAnonymous]
    [Area(HostRoutingConvention.SiteArea)]
    [OutputCache(PolicyName = SiteOutputCache.PolicyName)]
    public class SiteController(
        SitePageService sitePageService,
        RegistrationSettingsService registrationSettingsService,
        CampDayService campDayService,
        PublicCatalogService publicCatalogService,
        ParticipantPriceService participantPriceService,
        SiteStaffService siteStaffService,
        SiteFaqService siteFaqService,
        SiteProgramService siteProgramService,
        FileService fileService) : Controller
    {
        private const int NewsPageSize = 9;
        private const int LatestNewsCount = 3;
        private const int FrontPageNewsCount = 2;
        private const int MaxCalculatorCount = 10_000;
        private const string StaffPictureCacheControl = "public, max-age=3600";
        private const string RobotsText = "User-agent: *\nDisallow: /\nDisallow: /*\n";

        [HttpGet("/")]
        public async Task<IActionResult> Index()
        {
            var model = new FrontPageViewModel
            {
                LatestNews = await sitePageService.GetLatestNews(FrontPageNewsCount),
                Timeline = await GetTimeline()
            };

            return View(model);
        }

        [HttpGet("/robots.txt")]
        public IActionResult Robots()
        {
            return Content(RobotsText, "text/plain");
        }

        [HttpGet("/" + SiteNavigation.PracticalInfoPath)]
        public async Task<IActionResult> PracticalInfo()
        {
            var cards = SiteNavigation.PracticalInfoGroups.SelectMany(group => group.Cards);
            var model = new PracticalInfoPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage(SiteNavigation.PracticalInfoPath, SitePageType.Page),
                Timeline = await GetTimeline(),
                PublishedPaths = await sitePageService.GetPublishedPageSlugs(SiteNavigation.CmsPaths(cards))
            };

            return View(model);
        }

        [HttpGet("/tilmelding")]
        public async Task<IActionResult> Registration()
        {
            var model = new RegistrationPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage("tilmelding", SitePageType.Page),
                Timeline = await GetTimeline()
            };

            return View(model);
        }

        [HttpGet("/aktivitetskatalog")]
        public async Task<IActionResult> Catalog([FromQuery] string kategori, [FromQuery] string q)
        {
            var activities = await publicCatalogService.GetActivities();
            var search = q?.Trim() ?? "";
            var filtered = activities
                .Where(activity => string.IsNullOrEmpty(kategori) || activity.Categories.Contains(kategori))
                .Where(activity => search.Length == 0
                    || (activity.Name ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (activity.Summary ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (activity.Description ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var model = new CatalogPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage("aktivitetskatalog", SitePageType.Page),
                Registration = await registrationSettingsService.GetSettings() ?? new RegistrationSettingsDto(),
                Activities = filtered,
                Categories = activities.SelectMany(activity => activity.Categories).Distinct().Order().ToList(),
                SelectedCategory = kategori,
                Search = search,
                TotalCount = activities.Count
            };

            return View(model);
        }

        [HttpGet("/priser-og-betaling")]
        public async Task<IActionResult> Prices([FromQuery] int? hel, [FromQuery] int? halv)
        {
            var prices = await participantPriceService.GetPrices();
            var model = new PricesPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage("priser-og-betaling", SitePageType.Page),
                Prices = prices,
                Timeline = await GetTimeline(),
                FullWeekCount = Math.Clamp(hel ?? 0, 0, MaxCalculatorCount),
                HalfWeekCount = Math.Clamp(halv ?? 0, 0, MaxCalculatorCount),
                Calculated = hel != null || halv != null
            };

            if (model.Calculated && model.AllPricesSet)
            {
                model.Total = (long)model.FullWeekCount * prices.FullWeek.Value
                    + (long)model.HalfWeekCount * prices.HalfWeek.Value;
            }

            return View(model);
        }

        [HttpGet("/transport-og-bus")]
        public async Task<IActionResult> Transport()
        {
            var model = new TransportPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage("transport-og-bus", SitePageType.Page),
                Dates = CampDatesViewModel.From(await campDayService.GetDays())
            };

            return View(model);
        }

        [HttpGet("/" + SiteNavigation.StaffPath)]
        public async Task<IActionResult> Staff([FromQuery] string omraade)
        {
            var areas = await siteStaffService.GetPublicStaff();
            var model = new StaffPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage(SiteNavigation.StaffPath, SitePageType.Page),
                Areas = areas,
                SelectedArea = areas.Any(area => area.Key == omraade) ? omraade : null
            };

            return View(model);
        }

        [HttpGet("/" + SiteNavigation.StaffPath + "/billede/{publicId:guid}")]
        [OutputCache(NoStore = true)]
        public async Task<IActionResult> StaffPicture(Guid publicId)
        {
            if (!await siteStaffService.IsPublicStaffPicture(publicId)) return NotFound();

            var file = await fileService.Get(publicId);
            if (file == null) return NotFound();

            Response.Headers.CacheControl = StaffPictureCacheControl;

            return File(file.Content, file.ContentType);
        }

        [HttpGet("/" + SiteNavigation.FaqPath)]
        public async Task<IActionResult> Faq()
        {
            var model = new FaqPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage(SiteNavigation.FaqPath, SitePageType.Page),
                Items = await siteFaqService.GetPublishedItems()
            };

            return View(model);
        }

        [HttpGet("/" + SiteNavigation.ProgramPath)]
        public async Task<IActionResult> Program([FromQuery] string dag)
        {
            var days = await siteProgramService.GetPublishedDays();
            DateOnly? requested = DateOnly.TryParseExact(dag, "yyyy-MM-dd", out var date) ? date : null;
            var model = new ProgramPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage(SiteNavigation.ProgramPath, SitePageType.Page),
                Days = days,
                Selected = ProgramPageViewModel.Select(days, requested, SiteFormat.Today()),
                Camp = CampDatesViewModel.From(await campDayService.GetDays())
            };

            return View(model);
        }

        [HttpGet("/" + SiteNavigation.SafetyPath)]
        public async Task<IActionResult> Safety()
        {
            var page = await sitePageService.GetPublishedPage(SiteNavigation.SafetyPath, SitePageType.Page);
            if (page == null) return PageNotFound();

            return View(page);
        }

        [HttpGet("/" + SiteNavigation.ContactPath)]
        public async Task<IActionResult> Contact()
        {
            var publishedPaths = await sitePageService.GetPublishedPageSlugs([SiteNavigation.PrivacyPath]);
            var model = new ContactPageViewModel
            {
                Intro = await sitePageService.GetPublishedPage(SiteNavigation.ContactPath, SitePageType.Page),
                PrivacyPublished = publishedPaths.Contains(SiteNavigation.PrivacyPath)
            };

            return View(model);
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

        private async Task<SiteTimeline> GetTimeline()
        {
            var settings = await registrationSettingsService.GetSettings();
            var dates = await registrationSettingsService.GetDates();
            var campDays = await campDayService.GetDays();

            var hasProgram = await siteProgramService.HasPublishedDays();

            return SiteTimeline.Create(settings, dates, campDays, SiteFormat.Today(), hasProgram);
        }

        private ViewResult PageNotFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;

            return View(nameof(PageNotFound));
        }
    }
}
