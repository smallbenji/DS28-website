using DS.Domain.DTOs;
using DS.Domain.Models;

namespace DS.Backend.Areas.Site.Models
{
    public class FrontPageViewModel
    {
        public List<SiteNewsItemDto> LatestNews { get; set; } = [];
        public SiteTimeline Timeline { get; set; }
    }

    public class PracticalInfoPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public SiteTimeline Timeline { get; set; }
        public HashSet<string> PublishedPaths { get; set; } = [];
    }

    public class CampDatesViewModel
    {
        public DateOnly? Arrival { get; set; }
        public DateOnly? Departure { get; set; }
        public List<DateOnly> ChangeDays { get; set; } = [];
        public string FirstHalf { get; set; } = SiteFormat.NotSet;
        public string SecondHalf { get; set; } = SiteFormat.NotSet;

        public static CampDatesViewModel From(List<CampDayDto> days)
        {
            if (days.Count == 0) return new CampDatesViewModel();

            return new CampDatesViewModel
            {
                Arrival = days.Min(day => day.Date),
                Departure = days.Max(day => day.Date),
                ChangeDays = days
                    .Where(day => day.Half == CampHalf.Both)
                    .Select(day => day.Date)
                    .OrderBy(date => date)
                    .ToList(),
                FirstHalf = PeriodOf(days, CampHalf.First),
                SecondHalf = PeriodOf(days, CampHalf.Second)
            };
        }

        private static string PeriodOf(List<CampDayDto> days, CampHalf half)
        {
            var dates = days.Where(day => day.Half == half || day.Half == CampHalf.Both).Select(day => day.Date).ToList();
            if (!days.Any(day => day.Half == half)) return SiteFormat.NotSet;

            return SiteFormat.Period(dates.Min(), dates.Max());
        }
    }

    public class RegistrationPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public SiteTimeline Timeline { get; set; }
    }

    public class CatalogPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public RegistrationSettingsDto Registration { get; set; }
        public List<PublicCatalogActivityDto> Activities { get; set; } = [];
        public List<string> Categories { get; set; } = [];
        public string SelectedCategory { get; set; }
        public string Search { get; set; }
        public int TotalCount { get; set; }
    }

    public class PricesPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public ParticipantPricesDto Prices { get; set; }
        public SiteTimeline Timeline { get; set; }
        public int FullWeekCount { get; set; }
        public int HalfWeekCount { get; set; }
        public bool Calculated { get; set; }
        public long? Total { get; set; }
        public bool AllPricesSet => Prices.FullWeek != null && Prices.HalfWeek != null;
    }

    public class FaqPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public List<PublishedSiteFaqItemDto> Items { get; set; } = [];
    }

    public class TransportPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public CampDatesViewModel Dates { get; set; }
    }

    public class StaffPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public List<PublicStaffAreaDto> Areas { get; set; } = [];
        public string SelectedArea { get; set; }
    }

    public class ContactPageViewModel
    {
        public PublishedSitePageDto Intro { get; set; }
        public bool PrivacyPublished { get; set; }
    }
}
