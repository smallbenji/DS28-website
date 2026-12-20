using DS.Application.Services.Finance;
using DS.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Controllers.ApiControllers
{
    [Authorize(Roles = nameof(AppRoles.FinanceView))]
    [Route("api/v1/finance/billing")]
    public class ParticipantBillingApiController(ParticipantBillingService billingService) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetBilling()
        {
            var billing = await billingService.GetBilling(HttpContext.RequestAborted);

            return Ok(billing);
        }
    }
}
