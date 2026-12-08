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
    [Authorize(Roles = nameof(AppRoles.SiteStaffManage))]
    [Route("api/v1/site/staff-areas")]
    public class SiteStaffAreaApiController(SiteStaffAreaService siteStaffAreaService, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetAreas()
        {
            var areas = await siteStaffAreaService.GetAreas();

            return Ok(areas);
        }

        [HttpPut("{positionId:int}")]
        public async Task<IActionResult> SetArea(int positionId, [FromBody] SiteStaffAreaUpsertDto data)
        {
            var result = await siteStaffAreaService.SetArea(positionId, data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpDelete("{positionId:int}")]
        public async Task<IActionResult> RemoveArea(int positionId)
        {
            var result = await siteStaffAreaService.RemoveArea(positionId);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result, noContent: true);
        }
    }
}
