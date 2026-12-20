using DS.Application.Services.Registration;
using DS.Backend.Areas.Site;
using DS.Backend.Extensions;
using DS.Domain;
using DS.Domain.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace DS.Backend.Controllers.ApiControllers
{
    [Authorize(Roles = nameof(AppRoles.FinanceView))]
    [Route("api/v1/participant-prices")]
    public class ParticipantPriceApiController(ParticipantPriceService priceService, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> GetPrices()
        {
            var prices = await priceService.GetPrices();

            return Ok(prices);
        }

        [HttpPut]
        [Authorize(Roles = nameof(AppRoles.FinanceManage))]
        public async Task<IActionResult> UpdatePrices([FromBody] ParticipantPricesDto data)
        {
            var result = await priceService.UpdatePrices(data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }
    }
}
