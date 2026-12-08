using DS.Application.Services.Site;
using DS.Backend.Areas.Site;
using DS.Backend.Extensions;
using DS.Domain;
using DS.Domain.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace DS.Backend.Controllers.ApiControllers
{
    [Authorize(Roles = $"{nameof(AppRoles.WordPressEditor)},{nameof(AppRoles.WordPressAdmin)}")]
    [Route("api/v1/site/pages")]
    public class SitePageApiController(SitePageService sitePageService, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetPages()
        {
            var pages = await sitePageService.GetPages();

            return Ok(pages);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetPage(int id)
        {
            var result = await sitePageService.GetPage(id);

            return this.ToActionResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreatePage([FromBody] SitePageUpsertDto data)
        {
            var result = await sitePageService.CreatePage(data);

            return this.ToActionResult(result);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdatePage(int id, [FromBody] SitePageUpsertDto data)
        {
            var result = await sitePageService.UpdatePage(id, data);
            await ClearSiteCache();

            return this.ToActionResult(result);
        }

        [HttpPost("{id:int}/publish")]
        public async Task<IActionResult> PublishPage(int id)
        {
            var result = await sitePageService.SetPublished(id, true);
            await ClearSiteCache();

            return this.ToActionResult(result);
        }

        [HttpPost("{id:int}/unpublish")]
        public async Task<IActionResult> UnpublishPage(int id)
        {
            var result = await sitePageService.SetPublished(id, false);
            await ClearSiteCache();

            return this.ToActionResult(result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeletePage(int id)
        {
            var result = await sitePageService.DeletePage(id);
            await ClearSiteCache();

            return this.ToActionResult(result, noContent: true);
        }

        private async Task ClearSiteCache()
        {
            await outputCache.EvictByTagAsync(SiteOutputCache.Tag, HttpContext.RequestAborted);
        }
    }
}
