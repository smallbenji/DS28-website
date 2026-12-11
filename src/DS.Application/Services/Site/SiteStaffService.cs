using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public class SiteStaffService(IDataDbContext dataDb)
    {
        private const int MaxTitleLength = 200;

        private record StaffPosition(OrgPosition Position, SiteStaffArea Area);

        public async Task<List<SiteStaffCandidateDto>> GetCandidates()
        {
            var positions = await GetStaffPositionsAsync();
            var members = await dataDb.SiteStaffMembers.AsNoTracking().ToDictionaryAsync(member => member.UserId);
            var userIds = positions.Keys.Union(members.Keys).ToList();

            var users = await dataDb.Users
                .AsNoTracking()
                .Include(user => user.Group)
                .Include(user => user.ProfilePicture)
                .Where(user => userIds.Contains(user.Id))
                .ToListAsync();

            return users
                .Select(user =>
                {
                    positions.TryGetValue(user.Id, out var position);
                    members.TryGetValue(user.Id, out var member);

                    return new SiteStaffCandidateDto
                    {
                        UserId = user.Id,
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        ProfilePicture = new UserSummaryDto(user).ProfilePicture,
                        PositionTitle = position?.Position.Title,
                        AreaName = position?.Area?.PublicName,
                        GroupDistrict = user.Group?.District,
                        IsListed = member != null,
                        Title = member?.Title,
                        District = member?.District,
                        SortOrder = member?.SortOrder ?? 0
                    };
                })
                .OrderBy(candidate => candidate.AreaName == null)
                .ThenBy(candidate => candidate.AreaName)
                .ThenBy(candidate => candidate.FirstName)
                .ThenBy(candidate => candidate.LastName)
                .ToList();
        }

        public async Task<ServiceResult> SetMember(string userId, SiteStaffMemberUpsertDto data)
        {
            if (data == null) return new ServiceResult(ServiceOutcome.Invalid, "Angiv oplysningerne til stabslisten.");

            var userExists = await dataDb.Users.AnyAsync(user => user.Id == userId);
            if (!userExists) return new ServiceResult(ServiceOutcome.NotFound, "Brugeren findes ikke.");

            var positions = await GetStaffPositionsAsync();
            var title = string.IsNullOrWhiteSpace(data.Title) ? null : data.Title.Trim();
            if (!positions.ContainsKey(userId)) return new ServiceResult(ServiceOutcome.Invalid, "Brugeren har ingen stilling, der kan stå på stabslisten.");
            if (title?.Length > MaxTitleLength) return new ServiceResult(ServiceOutcome.Invalid, $"Titlen må højst være {MaxTitleLength} tegn.");
            if (data.District != null && !Enum.IsDefined(data.District.Value)) return new ServiceResult(ServiceOutcome.Invalid, "Ukendt distrikt.");
            if (data.SortOrder < 0) return new ServiceResult(ServiceOutcome.Invalid, "Rækkefølgen skal være 0 eller større.");

            var member = await dataDb.SiteStaffMembers.SingleOrDefaultAsync(candidate => candidate.UserId == userId);
            if (member == null)
            {
                member = new SiteStaffMember { UserId = userId };
                dataDb.SiteStaffMembers.Add(member);
            }

            member.Title = title;
            member.District = data.District;
            member.SortOrder = data.SortOrder;
            await dataDb.SaveChangesAsync();

            return new ServiceResult(ServiceOutcome.Success);
        }

        public async Task<ServiceResult> RemoveMember(string userId)
        {
            var member = await dataDb.SiteStaffMembers.SingleOrDefaultAsync(candidate => candidate.UserId == userId);
            if (member == null) return new ServiceResult(ServiceOutcome.NotFound, "Brugeren står ikke på stabslisten.");

            dataDb.SiteStaffMembers.Remove(member);
            await dataDb.SaveChangesAsync();

            return new ServiceResult(ServiceOutcome.Success);
        }

        private async Task<Dictionary<string, StaffPosition>> GetStaffPositionsAsync()
        {
            var positions = await dataDb.OrgPositions
                .AsNoTracking()
                .Include(position => position.Holders)
                .ToListAsync();
            var areas = await dataDb.SiteStaffAreas.AsNoTracking().ToDictionaryAsync(area => area.PositionId);
            var byId = positions.ToDictionary(position => position.Id);

            return positions
                .Where(position => !position.IsSystem && position.PaForPositionId == null)
                .SelectMany(position => position.Holders.Select(holder => (holder.UserId, Staff: new StaffPosition(position, FindArea(position, byId, areas)))))
                .GroupBy(entry => entry.UserId)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .Select(entry => entry.Staff)
                        .OrderBy(staff => staff.Area == null)
                        .ThenBy(staff => staff.Area?.SortOrder)
                        .ThenBy(staff => staff.Position.Title)
                        .First());
        }

        private static SiteStaffArea FindArea(OrgPosition position, Dictionary<int, OrgPosition> byId, Dictionary<int, SiteStaffArea> areas)
        {
            var current = position;
            var visited = new HashSet<int>();
            while (current != null && visited.Add(current.Id))
            {
                if (areas.TryGetValue(current.Id, out var area)) return area;

                current = current.ParentPositionId is int parentId ? byId.GetValueOrDefault(parentId) : null;
            }

            return null;
        }
    }
}
