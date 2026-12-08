namespace DS.Backend.Areas.Site
{
    public static class SiteOutputCache
    {
        public const string PolicyName = "Site";
        public const string Tag = "site";
        public static readonly TimeSpan Duration = TimeSpan.FromMinutes(5);
    }
}
