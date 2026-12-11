using System.Globalization;
using DS.Domain.Models;

namespace DS.Backend.Areas.Site
{
    public static class SiteFormat
    {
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
            return date.ToString("dddd d. MMMM yyyy", Danish);
        }

        public static string ShortDay(DateOnly date)
        {
            return date.ToString("d. MMMM", Danish);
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
