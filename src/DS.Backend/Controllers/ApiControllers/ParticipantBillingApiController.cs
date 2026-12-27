using DS.Application.Services.Finance;
using DS.Backend.Extensions;
using DS.Domain;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Controllers.ApiControllers
{
    [Authorize(Roles = nameof(AppRoles.FinanceView))]
    [Route("api/v1/finance/billing")]
    public class ParticipantBillingApiController(BillingBasisService basisService, UserManager<User> userManager) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetBilling()
        {
            var billing = await basisService.GetBilling(HttpContext.RequestAborted);

            return Ok(billing);
        }

        [HttpGet("{groupId:int}/bases")]
        public async Task<IActionResult> GetBases(int groupId)
        {
            var bases = await basisService.GetHistory(groupId, HttpContext.RequestAborted);

            return Ok(bases);
        }

        [HttpPost("{groupId:int}/bases")]
        [Authorize(Roles = nameof(AppRoles.FinanceManage))]
        public async Task<IActionResult> SaveBasis(int groupId, [FromBody] BillingBasisCreateDto data)
        {
            if (data == null) return BadRequest();

            var result = await basisService.Save(groupId, data, userManager.GetUserId(User), HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }
    }
}
