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
    [Route("api/v1/registration-settings")]
    public class RegistrationSettingsApiController(RegistrationSettingsService settingsService, IOutputCacheStore outputCache) : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetSettings()
        {
            var settings = await settingsService.GetSettings();
            if (settings == null) return NotFound("Tilmeldingsindstillingerne kunne ikke findes.");

            return Ok(settings);
        }

        [Authorize(Roles = nameof(AppRoles.PreSignupManage))]
        [HttpPut]
        public async Task<IActionResult> UpdateSettings([FromBody] RegistrationSettingsDto data)
        {
            var hasChange = data != null
                && (data.IsPreSignupOpen != null
                    || data.IsSignupOpen != null
                    || data.IsActivityWishRoundOpen != null
                    || data.IsActivitySignupOpen != null);
            if (!hasChange || !ModelState.IsValid)
            {
                return BadRequest("Angiv, om forhåndstilmeldingen, den endelige tilmelding, aktivitetsønskerunden eller den endelige aktivitetstilmelding skal være åben eller lukket.");
            }

            var settings = await settingsService.UpdateSettings(data);
            if (settings == null) return NotFound("Tilmeldingsindstillingerne kunne ikke findes.");

            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return Ok(settings);
        }

        [Authorize(Roles = nameof(AppRoles.PreSignupManage))]
        [HttpGet("dates")]
        public async Task<IActionResult> GetDates()
        {
            var dates = await settingsService.GetDates();
            if (dates == null) return NotFound("Tilmeldingsindstillingerne kunne ikke findes.");

            return Ok(dates);
        }

        [Authorize(Roles = nameof(AppRoles.PreSignupManage))]
        [HttpPut("dates")]
        public async Task<IActionResult> UpdateDates([FromBody] RegistrationDatesDto data)
        {
            var result = await settingsService.UpdateDates(data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }
    }
}
