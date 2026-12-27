using DS.Application.Services.Materials;
using DS.Backend.Extensions;
using DS.Domain;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Controllers.ApiControllers
{
    [ApiController]
    [Authorize(Roles = $"{nameof(AppRoles.MaterialView)},{nameof(AppRoles.FinanceView)}")]
    [Route("api/v1/material-orders")]
    public class MaterialOrderApiController(MaterialOrderService orderService, UserManager<User> userManager) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            return Ok(await orderService.GetOrders(HttpContext.RequestAborted));
        }

        [HttpGet("options")]
        [Authorize(Roles = nameof(AppRoles.MaterialManage))]
        public async Task<IActionResult> GetOptions()
        {
            return Ok(await orderService.GetOptions(HttpContext.RequestAborted));
        }

        [HttpPost]
        [Authorize(Roles = nameof(AppRoles.MaterialManage))]
        public async Task<IActionResult> Create([FromBody] MaterialOrderCreateDto data)
        {
            var result = await orderService.Create(data, userManager.GetUserId(User), HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = nameof(AppRoles.MaterialManage))]
        public async Task<IActionResult> Update(int id, [FromBody] MaterialOrderUpdateDto data)
        {
            var result = await orderService.Update(id, data, HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpPost("{id:int}/place")]
        [Authorize(Roles = nameof(AppRoles.MaterialManage))]
        public async Task<IActionResult> Place(int id)
        {
            var result = await orderService.Place(id, userManager.GetUserId(User), HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpPost("{id:int}/cancel")]
        [Authorize(Roles = nameof(AppRoles.MaterialManage))]
        public async Task<IActionResult> Cancel(int id, [FromBody] MaterialOrderCancelDto data)
        {
            var result = await orderService.Cancel(id, data, userManager.GetUserId(User), HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }
    }
}
