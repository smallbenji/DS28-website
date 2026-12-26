using System.Globalization;
using DS.Application.Services.Site;
using DS.Domain.DTOs;

namespace DS.Backend.Areas.Site.Models
{
    public record ProgramPart(string Title, string Css, List<SiteProgramItemDto> Items);

    public class ProgramPageViewModel
    {
        private static readonly TimeOnly DaytimeStart = new(10, 0);
        private static readonly TimeOnly EveningStart = new(18, 0);
        private static readonly TimeOnly NightStart = new(22, 0);

        public PublishedSitePageDto Intro { get; set; }
        public List<SiteProgramDayDto> Days { get; set; } = [];
        public SiteProgramDayDto Selected { get; set; }
        public CampDatesViewModel Camp { get; set; }

        public static SiteProgramDayDto Select(List<SiteProgramDayDto> days, DateOnly? requested, DateOnly today)
        {
            return days.FirstOrDefault(day => day.Date == requested)
                ?? days.FirstOrDefault(day => day.Date == today)
                ?? days.FirstOrDefault();
        }

        public static List<ProgramPart> PartsOf(SiteProgramDayDto day)
        {
            return day.Items
                .GroupBy(PartOf)
                .Select(group => new ProgramPart(group.Key, group.Key.ToLowerInvariant(), group.ToList()))
                .ToList();
        }

        private static string PartOf(SiteProgramItemDto item)
        {
            var time = TimeOnly.Parse(item.StartTime, CultureInfo.InvariantCulture);
            if (time < SiteProgramService.DayStart || time >= NightStart) return "Nat";
            if (time < DaytimeStart) return "Morgen";

            return time < EveningStart ? "Dag" : "Aften";
        }
    }
}
