namespace DS.Backend.Routing
{
    public class HostSettings
    {
        public const string SectionName = "Hosts";

        public string[] Hq { get; set; } = [];
        public string[] Site { get; set; } = [];

        public bool IsSite(HostString host)
        {
            return Site.Contains(host.Host, StringComparer.OrdinalIgnoreCase);
        }

        public static HostSettings FromConfiguration(IConfiguration configuration)
        {
            var settings = configuration.GetSection(SectionName).Get<HostSettings>() ?? new HostSettings();
            if (settings.Hq.Length == 0) throw new InvalidOperationException($"{SectionName}:Hq skal indeholde mindst ét værtsnavn.");
            if (settings.Site.Length == 0) throw new InvalidOperationException($"{SectionName}:Site skal indeholde mindst ét værtsnavn.");

            var shared = settings.Hq.Intersect(settings.Site, StringComparer.OrdinalIgnoreCase).ToList();
            if (shared.Count > 0) throw new InvalidOperationException($"Værtsnavnene {string.Join(", ", shared)} står både under {SectionName}:Hq og {SectionName}:Site.");

            return settings;
        }
    }
}
