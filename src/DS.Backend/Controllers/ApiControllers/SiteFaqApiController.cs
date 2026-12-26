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
    [Route("api/v1/site/faq")]
    public class SiteFaqApiController(SiteFaqService siteFaqService, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetItems()
        {
            var items = await siteFaqService.GetItems();

            return Ok(items);
        }

        [HttpPost]
        public async Task<IActionResult> CreateItem([FromBody] SiteFaqItemUpsertDto data)
        {
            var result = await siteFaqService.CreateItem(data);
            await ClearSiteCache();

            return this.ToActionResult(result);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateItem(int id, [FromBody] SiteFaqItemUpsertDto data)
        {
            var result = await siteFaqService.UpdateItem(id, data);
            await ClearSiteCache();

            return this.ToActionResult(result);
        }

        [HttpPut("order")]
        public async Task<IActionResult> SetOrder([FromBody] SiteFaqOrderDto data)
        {
            var result = await siteFaqService.SetOrder(data);
            await ClearSiteCache();

            return this.ToActionResult(result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteItem(int id)
        {
            var result = await siteFaqService.DeleteItem(id);
            await ClearSiteCache();

            return this.ToActionResult(result, noContent: true);
        }

        private async Task ClearSiteCache()
        {
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);
        }
    }
}
