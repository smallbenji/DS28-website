using System.Globalization;
using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public class SiteProgramService(IDataDbContext dataDb)
    {
        public static readonly TimeOnly DayStart = new(5, 0);

        private const int MaxItems = 60;
        private const int MaxTitleLength = 100;
        private const int MaxDescriptionLength = 300;
        private const int MaxItemTitleLength = 120;
        private const int MaxItemDescriptionLength = 500;
        private const string TimeFormat = "HH:mm";

        private static readonly string[] Icons =
        [
            "aktiviteter", "besked", "bus", "grej", "kort", "leder", "lejrbål", "mad", "overnatning", "patrulje", "transport"
        ];

        public async Task<List<SiteProgramDayDto>> GetDays()
        {
            var campDays = await dataDb.CampDays.AsNoTracking().OrderBy(day => day.Date).ToListAsync();
            var programDays = await dataDb.SiteProgramDays.AsNoTracking().Include(day => day.Items).ToDictionaryAsync(day => day.CampDayId);

            return campDays.Select(campDay => ToDto(campDay, programDays.GetValueOrDefault(campDay.Id))).ToList();
        }

        public async Task<List<SiteProgramDayDto>> GetPublishedDays()
        {
            var days = await GetDays();

            return days.Where(day => day.IsPublished).ToList();
        }

        public async Task<bool> HasPublishedDays()
        {
            return await dataDb.SiteProgramDays.AnyAsync(day => day.IsPublished);
        }

        public async Task<ServiceResult<SiteProgramDayDto>> SaveDay(int campDayId, SiteProgramDayUpsertDto data)
        {
            var error = Validate(data);
            if (error != null) return new ServiceResult(ServiceOutcome.Invalid, error);

            var campDay = await dataDb.CampDays.AsNoTracking().SingleOrDefaultAsync(day => day.Id == campDayId);
            if (campDay == null) return new ServiceResult(ServiceOutcome.NotFound, "Lejrdagen findes ikke.");

            var day = await dataDb.SiteProgramDays.Include(candidate => candidate.Items).SingleOrDefaultAsync(candidate => candidate.CampDayId == campDayId);
            if (day == null)
            {
                day = new SiteProgramDay { CampDayId = campDayId };
                dataDb.SiteProgramDays.Add(day);
            }

            day.Title = Clean(data.Title);
            day.Description = Clean(data.Description);
            day.IsPublished = data.IsPublished;
            day.Items.Clear();
            day.Items.AddRange((data.Items ?? []).Select(ToItem));
            await dataDb.SaveChangesAsync();

            return new ServiceResult<SiteProgramDayDto>(ServiceOutcome.Success, ToDto(campDay, day));
        }

        private static string Validate(SiteProgramDayUpsertDto data)
        {
            if (data == null) return "Angiv dagens program.";
            if (Clean(data.Title).Length > MaxTitleLength) return $"Overskriften må højst være {MaxTitleLength} tegn.";
            if (Clean(data.Description).Length > MaxDescriptionLength) return $"Beskrivelsen må højst være {MaxDescriptionLength} tegn.";

            var items = data.Items ?? [];
            if (items.Count > MaxItems) return $"En dag kan højst have {MaxItems} punkter.";
            if (data.IsPublished && (Clean(data.Title).Length == 0 || items.Count == 0)) return "Skriv en overskrift og mindst ét punkt, før dagen udgives.";

            return items.Select(ValidateItem).FirstOrDefault(error => error != null);
        }

        private static string ValidateItem(SiteProgramItemDto item)
        {
            var title = Clean(item?.Title);
            if (title.Length == 0) return "Skriv en titel på alle punkter.";
            if (title.Length > MaxItemTitleLength) return $"Et punkts titel må højst være {MaxItemTitleLength} tegn.";
            if (!TryParseTime(item.StartTime, out _)) return $"Angiv et tidspunkt for \"{title}\".";
            if (Clean(item.Description).Length > MaxItemDescriptionLength) return $"Beskrivelsen af \"{title}\" må højst være {MaxItemDescriptionLength} tegn.";
            if (!string.IsNullOrEmpty(item.Icon) && !Icons.Contains(item.Icon)) return $"Ikonet på \"{title}\" findes ikke.";

            return null;
        }

        private static SiteProgramItem ToItem(SiteProgramItemDto item)
        {
            TryParseTime(item.StartTime, out var startTime);

            return new SiteProgramItem
            {
                StartTime = startTime,
                Title = Clean(item.Title),
                Description = Clean(item.Description),
                Icon = string.IsNullOrEmpty(item.Icon) ? null : item.Icon,
                IsLeadersOnly = item.IsLeadersOnly
            };
        }

        private static SiteProgramDayDto ToDto(CampDay campDay, SiteProgramDay day)
        {
            return new SiteProgramDayDto
            {
                CampDayId = campDay.Id,
                Date = campDay.Date,
                Title = day?.Title ?? "",
                Description = day?.Description ?? "",
                IsPublished = day?.IsPublished ?? false,
                Items = (day?.Items ?? [])
                    .OrderBy(item => item.StartTime < DayStart)
                    .ThenBy(item => item.StartTime)
                    .ThenBy(item => item.Id)
                    .Select(item => new SiteProgramItemDto
                    {
                        StartTime = item.StartTime.ToString(TimeFormat, CultureInfo.InvariantCulture),
                        Title = item.Title,
                        Description = item.Description,
                        Icon = item.Icon,
                        IsLeadersOnly = item.IsLeadersOnly
                    })
                    .ToList()
            };
        }

        private static bool TryParseTime(string value, out TimeOnly time)
        {
            return TimeOnly.TryParseExact(value, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        }

        private static string Clean(string value)
        {
            return value?.Trim() ?? "";
        }
    }
}
