namespace DS.Backend.Areas.Site
{
    public record SiteLinkCard(string Title, string Description, string Path, string Icon, string LinkText, bool IsCmsPage = false);

    public record SiteLinkGroup(string Title, List<SiteLinkCard> Cards);

    public record SiteMenuItem(string Title, string Path);

    public static class SiteNavigation
    {
        public const string PracticalInfoPath = "praktisk-info";
        public const string PracticalInfoTitle = "Praktisk info";
        public const string StaffPath = "mod-staben";

        public static readonly string[] PracticalInfoChildPaths = ["tilmelding", "aktivitetskatalog", "priser-og-betaling", "transport-og-bus"];

        public static readonly List<SiteMenuItem> MenuItems =
        [
            new("Forside", ""),
            new("Tilmelding", "tilmelding"),
            new(PracticalInfoTitle, PracticalInfoPath),
            new("Nyt fra lejren", "nyt"),
            new("Mød staben", StaffPath)
        ];

        public static readonly SiteLinkCard Staff = new("Mød staben", "Hvem står for hvad i hovedstaben.", StaffPath, "mod-staben.svg", "Mød staben");
        public static readonly SiteLinkCard Faq = new("HQ FAQ", "Brugere, glemt kode og hvad vi bruger jeres data til.", "hq-faq", "hq-faq.svg", "Læs FAQ", true);
        public static readonly SiteLinkCard Contact = new("Kontakt os", "Skriv til lejrens mail med spørgsmål.", "kontakt-os", "kontakt-os.svg", "Skriv til os", true);

        public static readonly List<SiteLinkGroup> PracticalInfoGroups =
        [
            new("Før lejren",
            [
                new("Tilmelding", "Sådan melder I gruppen, spejderne og aktiviteterne til på HQ.", "tilmelding", "tilmelding.svg", "Læs mere"),
                new("Aktivitetskatalog", "Alle aktiviteter på lejren. Find patruljens favoritter.", "aktivitetskatalog", "aktivitetskatalog.svg", "Læs mere"),
                Faq with { LinkText = "Læs mere" },
                new("Priser og betaling", "Hvad det koster, og hvordan gruppen betaler.", "priser-og-betaling", "priser.svg", "Se priserne")
            ]),
            new("Under lejren",
            [
                new("Transport og bus", "Sådan kommer I til og fra Tydal Spejdercenter.", "transport-og-bus", "transport.svg", "Find vej"),
                new("Program", "Dag for dag fra ankomst til afrejse.", "program", "program.svg", "Læs mere", true),
                new("Lejrområdet", "Kort over lejren og hvor jeres gruppe bor.", "lejromradet", "lejromradet.svg", "Læs mere", true),
                new("Sikkerhed og førstehjælp", "Hvad I gør, hvis uheldet er ude.", "sikkerhed-og-forstehjaelp", "sikkerhed.svg", "Læs mere", true)
            ]),
            new("Kontakt og nyt",
            [
                new("Nyt fra lejren", "De seneste opslag fra staben.", "nyt", "nyt.svg", "Læs mere"),
                Staff with { LinkText = "Læs mere" },
                Contact with { LinkText = "Læs mere" },
                new("DS28 HQ", "Log ind og tilmeld jer.", null, "hq.svg", "Gå til HQ")
            ])
        ];

        public static readonly List<SiteLinkCard> FrontPageShortcuts =
        [
            Staff with { Description = "Se hvem der står bag DS28." },
            Faq with { Description = "Tilmelding, brugere, glemt kode og jeres data på DS28 HQ." },
            Contact with { Description = "Spørgsmål eller lyst til at give en hånd? Skriv til os." }
        ];

        public static readonly List<SiteLinkCard> FooterLinks =
        [
            new(PracticalInfoTitle, "", PracticalInfoPath, "", ""),
            new("Tilmelding", "", "tilmelding", "", ""),
            Faq,
            Contact,
            new("Privatlivspolitik", "", "privatlivspolitik", "", "", true),
            new("Cookiepolitik", "", "cookiepolitik", "", "", true)
        ];

        public static IEnumerable<string> CmsPaths(IEnumerable<SiteLinkCard> cards)
        {
            return cards.Where(card => card.IsCmsPage).Select(card => card.Path);
        }

        public static bool IsAvailable(SiteLinkCard card, ISet<string> publishedPaths)
        {
            return !card.IsCmsPage || publishedPaths.Contains(card.Path);
        }

        public static string ActiveMenuPath(string path, List<SiteMenuItem> items)
        {
            var match = items.FirstOrDefault(item => item.Path == path || (item.Path.Length > 0 && path.StartsWith(item.Path + "/")));
            if (match != null) return match.Path;

            return IsUnderPracticalInfo(path) ? PracticalInfoPath : null;
        }

        public static bool IsUnderPracticalInfo(string path)
        {
            return path == PracticalInfoPath || PracticalInfoChildPaths.Contains(path);
        }
    }
}
