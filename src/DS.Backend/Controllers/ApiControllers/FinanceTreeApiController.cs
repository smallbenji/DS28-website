using DS.Application.Services.Finance;
using DS.Backend.Extensions;
using DS.Domain;
using DS.Domain.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DS.Backend.Controllers.ApiControllers
{
    [ApiController]
    [Authorize(Roles = nameof(AppRoles.FinanceView))]
    [Route("api/v1/finance/tree")]
    public class FinanceTreeApiController(FinanceTreeService financeTree) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetTree(CancellationToken cancellationToken)
        {
            return Ok(await financeTree.GetTree(cancellationToken));
        }

        [HttpPost("categories")]
        [Authorize(Roles = nameof(AppRoles.FinanceManage))]
        public async Task<IActionResult> CreateCategory([FromBody] FinanceCategoryCreateDto data, CancellationToken cancellationToken)
        {
            return this.ToActionResult(await financeTree.CreateCategory(data, cancellationToken));
        }

        [HttpPut("categories/{id:int}")]
        [Authorize(Roles = nameof(AppRoles.FinanceManage))]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] FinanceCategoryUpdateDto data, CancellationToken cancellationToken)
        {
            return this.ToActionResult(await financeTree.UpdateCategory(id, data, cancellationToken));
        }

        [HttpPost("entries")]
        [Authorize(Roles = nameof(AppRoles.FinanceManage))]
        public async Task<IActionResult> CreateEntry([FromBody] FinanceEntryCreateDto data, CancellationToken cancellationToken)
        {
            return this.ToActionResult(await financeTree.CreateEntry(data, cancellationToken));
        }

        [HttpPut("entries/{id:int}")]
        [Authorize(Roles = nameof(AppRoles.FinanceManage))]
        public async Task<IActionResult> UpdateEntry(int id, [FromBody] FinanceEntryUpdateDto data, CancellationToken cancellationToken)
        {
            return this.ToActionResult(await financeTree.UpdateEntry(id, data, cancellationToken));
        }
    }
}
