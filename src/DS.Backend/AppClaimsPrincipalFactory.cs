using DS.Application.Services.Organization;
using DS.Domain.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using DS.Domain;

namespace DS.Backend;

public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<User, Role>
{
    private readonly EffectiveGroupResolver effectiveGroupResolver;

    public AppClaimsPrincipalFactory(
        UserManager<User> userManager,
        RoleManager<Role> roleManager,
        IOptions<IdentityOptions> optionsAccessor,
        EffectiveGroupResolver effectiveGroupResolver)
        : base(userManager, roleManager, optionsAccessor)
    {
        this.effectiveGroupResolver = effectiveGroupResolver;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        var fullName = string.Join(" ", new[] { user.FirstName, user.LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        if (!string.IsNullOrWhiteSpace(fullName) && !identity.HasClaim(c => c.Type == "full_name"))
        {
            identity.AddClaim(new Claim("full_name", fullName));
        }

        var effectiveGroups = await effectiveGroupResolver.GetEffectiveGroupsAsync(user);

        foreach (var group in effectiveGroups)
        {
            if (!identity.HasClaim(identity.RoleClaimType, group))
            {
                identity.AddClaim(new Claim(identity.RoleClaimType, group));
            }
        }

        foreach (var subRole in AppAccess.ResolveAppRoles(effectiveGroups))
        {
            if (!identity.HasClaim(identity.RoleClaimType, subRole))
            {
                identity.AddClaim(new Claim(identity.RoleClaimType, subRole));
            }
        }

        return identity;
    }
}
