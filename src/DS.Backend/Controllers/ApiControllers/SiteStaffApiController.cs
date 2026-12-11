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
    [Route("api/v1/site/staff")]
    public class SiteStaffApiController(SiteStaffService siteStaffService, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetCandidates()
        {
            var candidates = await siteStaffService.GetCandidates();

            return Ok(candidates);
        }

        [HttpPut("{userId}")]
        public async Task<IActionResult> SetMember(string userId, [FromBody] SiteStaffMemberUpsertDto data)
        {
            var result = await siteStaffService.SetMember(userId, data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result, noContent: true);
        }

        [HttpDelete("{userId}")]
        public async Task<IActionResult> RemoveMember(string userId)
        {
            var result = await siteStaffService.RemoveMember(userId);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result, noContent: true);
        }
    }
}
