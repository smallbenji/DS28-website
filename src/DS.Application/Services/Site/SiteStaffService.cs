using System.Globalization;
using System.Text;
using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public class SiteStaffService(IDataDbContext dataDb)
    {
        private const int MaxTitleLength = 200;
        private const string OtherAreaName = "Øvrige";
        private const string FallbackAreaKey = "udvalg";

        private record StaffPosition(OrgPosition Position, SiteStaffArea Area);

        private record ListedMember(SiteStaffMember Member, StaffPosition Staff);

        public async Task<List<PublicStaffAreaDto>> GetPublicStaff()
        {
            var positions = await GetStaffPositionsAsync();
            var members = await dataDb.SiteStaffMembers
                .AsNoTracking()
                .Include(member => member.User).ThenInclude(user => user.Group)
                .Include(member => member.User).ThenInclude(user => user.ProfilePicture)
                .ToListAsync();
            var areas = await dataDb.SiteStaffAreas
                .AsNoTracking()
                .Include(area => area.LogoFile)
                .Where(area => area.Position.DeletedAt == null)
                .OrderBy(area => area.SortOrder)
                .ThenBy(area => area.PublicName)
                .ToListAsync();

            var listed = members
                .Where(member => member.User != null && positions.ContainsKey(member.UserId))
                .Select(member => new ListedMember(member, positions[member.UserId]))
                .ToList();
            var areaIds = areas.Select(area => area.PositionId).ToHashSet();
            var usedKeys = new HashSet<string>();
            var result = new List<PublicStaffAreaDto>();

            foreach (var area in areas)
            {
                var areaMembers = listed.Where(entry => entry.Staff.Area?.PositionId == area.PositionId).ToList();
                if (areaMembers.Count == 0 && area.OpenSpots == null) continue;

                result.Add(new PublicStaffAreaDto
                {
                    Key = UniqueKey(area.PublicName, usedKeys),
                    Name = area.PublicName,
                    LogoPublicId = area.LogoFile is { IsPublic: true, Status: StoredFileStatus.Ready } logo ? logo.PublicId : null,
                    OpenSpots = area.OpenSpots,
                    Members = ToPublicMembers(areaMembers)
                });
            }

            var others = listed
                .Where(entry => entry.Staff.Area == null || !areaIds.Contains(entry.Staff.Area.PositionId))
                .ToList();
            if (others.Count > 0)
            {
                result.Add(new PublicStaffAreaDto
                {
                    Key = UniqueKey(OtherAreaName, usedKeys),
                    Name = OtherAreaName,
                    Members = ToPublicMembers(others)
                });
            }

            return result;
        }

        public async Task<bool> IsPublicStaffPicture(Guid publicId)
        {
            var staff = await GetPublicStaff();

            return staff.Any(area => area.Members.Any(member => member.PicturePublicId == publicId));
        }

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

        private static List<PublicStaffMemberDto> ToPublicMembers(IEnumerable<ListedMember> entries)
        {
            return entries
                .OrderBy(entry => entry.Member.SortOrder)
                .ThenBy(entry => entry.Member.User.FirstName)
                .ThenBy(entry => entry.Member.User.LastName)
                .Select(entry =>
                {
                    var user = entry.Member.User;
                    var name = user.GetFullName().Trim();

                    return new PublicStaffMemberDto
                    {
                        Name = name,
                        Initials = Initials(name),
                        Title = entry.Member.Title ?? entry.Staff.Position.Title,
                        District = entry.Member.District ?? user.Group?.District,
                        PicturePublicId = user.ProfilePicture is { Status: StoredFileStatus.Ready } picture ? picture.PublicId : null
                    };
                })
                .ToList();
        }

        private static string Initials(string name)
        {
            var parts = name.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "";

            var first = char.ToUpperInvariant(parts[0][0]).ToString();

            return parts.Length == 1 ? first : first + char.ToUpperInvariant(parts[^1][0]);
        }

        private static string UniqueKey(string name, HashSet<string> usedKeys)
        {
            var baseKey = Slugify(name);
            if (baseKey.Length == 0) baseKey = FallbackAreaKey;

            var key = baseKey;
            for (var suffix = 2; !usedKeys.Add(key); suffix++)
            {
                key = $"{baseKey}-{suffix}";
            }

            return key;
        }

        private static string Slugify(string value)
        {
            var normalized = value
                .ToLowerInvariant()
                .Replace("æ", "ae")
                .Replace("ø", "o")
                .Replace("å", "a")
                .Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();

            foreach (var character in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;

                if (character is >= 'a' and <= 'z' or >= '0' and <= '9')
                {
                    builder.Append(character);
                }
                else if (builder.Length > 0 && builder[^1] != '-')
                {
                    builder.Append('-');
                }
            }

            return builder.ToString().TrimEnd('-');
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
