using DS.Domain.Models;
using DS.Domain.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DS.Domain;

namespace DS.Backend.Controllers.ApiControllers
{
    [Authorize]
    [Route("/api/v1/home")]
    public class HomeApiController(UserManager<User> userManager) : Controller
    {
        public static List<HQPanelEntryDto> GetShortcuts(IUrlHelper Url)
        {
            return
            [
                // Adminfunktioner ligger samlet under /admin
                new()
                {
                    Title = "Admin",
                    Url = "/admin",
                    Icon = ["gear"],
                    RequiredRole = nameof(AppRoles.AdminAccess)
                },

                // Kun for roller der ikke er dækket af AdminAccess
                new()
                {
                    Title = "Aktivitetsmodul",
                    Url = "/activity",
                    Icon = ["newspaper"],
                    RequiredRole = nameof(AppRoles.ActivityView)
                },

                new()
                {
                    Title = "Økonomi",
                    Url = "/finance",
                    Icon = ["calculator"],
                    RequiredRole = nameof(AppRoles.FinanceView)
                },

                new()
                {
                    Title = "Materialer",
                    Url = "/material",
                    Icon = ["box"],
                    RequiredRole = nameof(AppRoles.MaterialView)
                },

                new()
                {
                    Title = "Organisation",
                    Url = "/org",
                    Icon = ["sitemap"],
                    RequiredRole = nameof(AppRoles.OrgView)
                },

                new()
                {
                    Title = "Tavler",
                    Url = "/board",
                    Icon = ["table-columns"],
                    RequiredRole = nameof(AppRoles.BoardView)
                },

                // No roles needed
                new()
                {
                    Title = "Hjemmeside",
                    Url = "https://distriktssommerlejr.dk",
                    Icon = ["globe"]
                },

                new()
                {
                    Title = "Wordpress login",
                    Url = "https://www.distriktssommerlejr.dk/wp-login.php?force_redirect=1",
                    Icon = ["fab", "wordpress"],
                    RequiredRoles =
                    [
                        nameof(AppRoles.WordPressEditor),
                        nameof(AppRoles.WordPressAdmin)
                    ]
                },

                // Not in use
                // new() { Title = "Tilmeldingssystem", Url = "#", Icon = ["fa-solid fa-plus-circle"] },
                // new() { Title = "Grafana", Url = "#", Icon = ["fa-solid fa-arrow-trend-up"] },
            ];
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var retval = new HomeViewModelDto()
            {
                Shortcuts = GetShortcuts(Url)
                    .Where(s => (s.RequiredRole == null || User.IsInRole(s.RequiredRole))
                        && (s.RequiredRoles == null || s.RequiredRoles.Length == 0
                            || s.RequiredRoles.Any(User.IsInRole)))
                    .ToList(),
            };

            var userId = userManager.GetUserId(HttpContext.User);
            var user = await userManager.Users
                .Include(x => x.Group)
                .FirstOrDefaultAsync(x => x.Id == userId);
            if (user != null && user.Group != null)
            {
                retval.Shortcuts.Add(new HQPanelEntryDto
                {
                    Title = "Gruppe",
                    Url = "/group",
                    Icon = ["users"]
                });
            }

            return Ok(retval);
        }
    }
}
