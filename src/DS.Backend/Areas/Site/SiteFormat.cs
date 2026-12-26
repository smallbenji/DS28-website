using System.Globalization;
using DS.Domain.Models;

namespace DS.Backend.Areas.Site
{
    public static class SiteFormat
    {
        public const string NotSet = "Ikke fastsat";

        private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
        private static readonly TimeZoneInfo DanishTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

        public static string Date(DateTime? utc)
        {
            if (utc == null) return "";

            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc), DanishTime);

            return local.ToString("d. MMMM yyyy", Danish);
        }

        public static string Day(DateOnly date)
        {
            var text = date.ToString("dddd d. MMMM yyyy", Danish);

            return char.ToUpper(text[0], Danish) + text[1..];
        }

        public static string WeekdayShort(DateOnly date)
        {
            return Danish.TextInfo.ToTitleCase(date.ToString("dddd", Danish)[..3]);
        }

        public static string ShortDay(DateOnly date)
        {
            return date.ToString("d. MMMM", Danish);
        }

        public static string LongDate(DateOnly? date)
        {
            return date == null ? NotSet : date.Value.ToString("d. MMMM yyyy", Danish).Replace(' ', '\u00a0');
        }

        public static string Period(DateOnly? from, DateOnly? to)
        {
            if (from == null && to == null) return NotSet;

            if (to == null) return "Åbner " + LongDate(from);

            if (from == null) return "Lukker " + LongDate(to);

            var start = from.Value.Year != to.Value.Year ? "d. MMMM yyyy" : from.Value.Month != to.Value.Month ? "d. MMMM" : "d'.'";

            return $"{from.Value.ToString(start, Danish).Replace(' ', '\u00a0')} til {LongDate(to)}";
        }

        public static DateOnly Today()
        {
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, DanishTime));
        }

        public static string Kroner(long amount)
        {
            return amount.ToString("N0", Danish) + " kr.";
        }

        public static string TimeslotStart(DateTime utc)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), DanishTime);

            return local.ToString("dddd d. MMMM 'kl.' HH.mm", Danish);
        }

        public static string ProgramTime(string time)
        {
            return TimeOnly.Parse(time, CultureInfo.InvariantCulture).ToString("H'.'mm", CultureInfo.InvariantCulture);
        }

        public static string DistrictName(District? district)
        {
            return district switch
            {
                District.FIONIA => "Fionia",
                District.DANEHOF => "Danehof",
                _ => ""
            };
        }

        public static string OpenSpots(int count)
        {
            return count == 1 ? "1 ledig plads" : $"{count} ledige pladser";
        }

        public static string IsoDate(DateTime? utc)
        {
            return utc == null ? "" : DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}
