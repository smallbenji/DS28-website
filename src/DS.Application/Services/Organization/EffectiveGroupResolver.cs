using DS.Application.Data;
using DS.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Organization
{
    public class EffectiveGroupResolver(IDataDbContext dataDb, UserManager<User> userManager)
    {
        public async Task<List<string>> GetEffectiveGroupsAsync(User user)
        {
            var directGroups = await userManager.GetRolesAsync(user);
            var positionGroups = await GetPositionGroups(user.Id).ToListAsync();

            return directGroups.Concat(positionGroups).Distinct().ToList();
        }

        private IQueryable<string> GetPositionGroups(string userId)
        {
            var ownGroups = dataDb.OrgPositionHolders
                .Where(holder => holder.UserId == userId && holder.Position.DeletedAt == null)
                .SelectMany(holder => holder.Position.Groups)
                .Select(group => group.GroupName);

            var inheritedGroups = dataDb.OrgPositionHolders
                .Where(holder => holder.UserId == userId
                    && holder.Position.DeletedAt == null
                    && holder.Position.PaForPosition != null
                    && holder.Position.PaForPosition.DeletedAt == null)
                .SelectMany(holder => holder.Position.PaForPosition.Groups)
                .Select(group => group.GroupName);

            return ownGroups.Concat(inheritedGroups).Distinct();
        }
    }
}
