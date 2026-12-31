namespace DS.Backend.Areas.Site
{
    public static class SiteSeason
    {
        public const string Christmas = "jul";
        public const string NewYear = "nytår";
        public const string None = "ingen";
        public const string QueryKey = "tema";

        public static string Current(HttpRequest request)
        {
            string requested = request.Query[QueryKey];

            return requested switch
            {
                Christmas or NewYear => requested,
                None => null,
                _ => ForDate(SiteFormat.Today())
            };
        }

        public static string ForDate(DateOnly date)
        {
            return (date.Month, date.Day) switch
            {
                (12, <= 27) => Christmas,
                (12, _) or (1, <= 2) => NewYear,
                _ => null
            };
        }
    }
}
