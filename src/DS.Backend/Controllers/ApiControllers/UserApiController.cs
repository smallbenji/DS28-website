using DS.Application.Services.AccessTokens;
using DS.Application.Services.Users;
using DS.Domain;
using DS.Domain.DTOs;
using DS.Domain.Models;
using DS.Backend.Areas.Site;
using DS.Backend.Extensions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace DS.Backend.Controllers.ApiControllers
{
    [Authorize(Roles = nameof(AppRoles.UsersView))]
    [Route("/api/v1/user")]
    public class UserApiController(UserService userService, AccessTokenService accessTokenService, UserManager<User> userManager, IAntiforgery antiforgery, IOutputCacheStore outputCache) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var result = await userService.GetUsers();

            return this.ToActionResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] UserDto data)
        {
            if (data == null) return BadRequest("Invalid request body.");

            if (string.IsNullOrWhiteSpace(data.Email)) return BadRequest("Email er påkrævet.");

            var result = await userService.CreateUser(data);

            return this.ToActionResult(result);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateUser([FromBody] UserDto data)
        {
            if (data == null) return BadRequest("Invalid request body.");

            if (string.IsNullOrWhiteSpace(data.Id)) return BadRequest("Bruger-id er påkrævet.");

            var result = await userService.UpdateUser(data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpPut("{id}/profile-picture")]
        [Authorize(Roles = nameof(AppRoles.UsersEditProfilePicture))]
        public async Task<IActionResult> UpdateProfilePicture(string id, [FromBody] UpdateProfilePictureDto data)
        {
            if (data == null) return BadRequest("Invalid request body.");

            var result = await userService.UpdateProfilePicture(userManager.GetUserId(User), id, data);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpGet("{id}/notifications")]
        public async Task<IActionResult> GetNotifications(string id)
        {
            var result = await userService.GetNotifications(id);

            return this.ToActionResult(result);
        }

        [HttpPut("{id}/notifications")]
        public async Task<IActionResult> UpdateNotifications(string id, [FromBody] UpdateNotificationPreferencesDto data)
        {
            if (data == null) return BadRequest("Invalid request body.");

            var result = await userService.UpdateNotifications(id, data);

            return this.ToActionResult(result);
        }

        [HttpPut("{id}/role/add")]
        public async Task<IActionResult> AddUserToRole([FromBody] string role, string id)
        {
            if (string.IsNullOrWhiteSpace(role)) return BadRequest("Role is required.");

            var result = await userService.AddUserToRole(userManager.GetUserId(User), role, id);

            return this.ToActionResult(result);
        }

        [HttpPut("{id}/role/remove")]
        public async Task<IActionResult> RemoveUserToRole([FromBody] string role, string id)
        {
            if (string.IsNullOrWhiteSpace(role)) return BadRequest("Role is required.");

            var result = await userService.RemoveUserToRole(userManager.GetUserId(User), role, id);

            return this.ToActionResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = nameof(AppRoles.UsersDelete))]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var result = await userService.DeleteUser(id);
            await outputCache.ClearSiteCacheAsync(HttpContext.RequestAborted);

            return this.ToActionResult(result);
        }

        [HttpPut("{id}/lock")]
        [Authorize(Roles = nameof(AppRoles.UsersLock))]
        public async Task<IActionResult> LockUser(string id)
        {
            var result = await userService.LockUser(id);

            return this.ToActionResult(result);
        }

        [HttpPut("{id}/unlock")]
        [Authorize(Roles = nameof(AppRoles.UsersLock))]
        public async Task<IActionResult> UnlockUser(string id)
        {
            var result = await userService.UnlockUser(id);

            return this.ToActionResult(result);
        }

        [HttpGet("{id}/access-tokens")]
        [Authorize(Roles = nameof(AppRoles.UsersLock))]
        public async Task<IActionResult> GetAccessTokens(string id)
        {
            var result = await accessTokenService.GetActiveTokensForUser(id);

            return this.ToActionResult(result);
        }

        [HttpDelete("{id}/access-tokens/{tokenId:int}")]
        [Authorize(Roles = nameof(AppRoles.UsersLock))]
        public async Task<IActionResult> RevokeAccessToken(string id, int tokenId)
        {
            var result = await accessTokenService.RevokeToken(id, tokenId);

            return this.ToActionResult(result);
        }

        [HttpDelete("{id}/access-tokens")]
        [Authorize(Roles = nameof(AppRoles.UsersLock))]
        public async Task<IActionResult> RevokeAllAccessTokens(string id)
        {
            var result = await accessTokenService.RevokeAllTokens(id);

            return this.ToActionResult(result);
        }

        [HttpGet("assignable-groups")]
        public async Task<IActionResult> GetAssignableGroups()
        {
            var result = await userService.GetAssignableGroups(userManager.GetUserId(User));

            return this.ToActionResult(result);
        }

        [HttpGet("groups")]
        public async Task<IActionResult> GetGroups()
        {
            var result = await userService.GetGroups();

            return this.ToActionResult(result);
        }

        [HttpGet("reset-password-link/antiforgery")]
        [Authorize(Roles = nameof(AppRoles.UsersResetPassword))]
        public IActionResult GetResetPasswordLinkAntiforgeryToken()
        {
            var tokens = antiforgery.GetAndStoreTokens(HttpContext);

            return Ok(new { token = tokens.RequestToken });
        }

        [HttpPost("{id}/reset-password-link")]
        [Authorize(Roles = nameof(AppRoles.UsersResetPassword))]
        public async Task<IActionResult> CreateResetPasswordLink(string id)
        {
            var result = await userService.CreateResetPasswordLink($"{Request.Scheme}://{Request.Host}", id);

            return this.ToActionResult(result);
        }

        [HttpPost("invite")]
        public async Task<IActionResult> InviteUser([FromBody] UserInvitationDto data)
        {
            if (data == null) return BadRequest("Invalid request body.");

            var result = await userService.InviteUser(userManager.GetUserId(User), data);

            return this.ToActionResult(result);
        }
    }
}
