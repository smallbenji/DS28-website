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
    [Route("api/v1/site/program")]
    public class SiteProgramApiController(SiteProgramService siteProgramService, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetDays()
        {
            var days = await siteProgramService.GetDays();

            return Ok(days);
        }

        [HttpPut("{campDayId:int}")]
        public async Task<IActionResult> SaveDay(int campDayId, [FromBody] SiteProgramDayUpsertDto data)
        {
            var result = await siteProgramService.SaveDay(campDayId, data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }
    }
}
