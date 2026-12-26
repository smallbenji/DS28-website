namespace DS.Backend.Areas.Site
{
    public record SiteLinkCard(string Title, string Description, string Path, string Icon, bool IsCmsPage = false);

    public record SiteLinkGroup(string Title, List<SiteLinkCard> Cards);

    public record SiteMenuItem(string Title, string Path);

    public static class SiteNavigation
    {
        public const string PracticalInfoPath = "praktisk-info";
        public const string PracticalInfoTitle = "Praktisk info";
        public const string FaqPath = "hq-faq";
        public const string ProgramPath = "program";
        public const string SafetyPath = "sikkerhed-og-forstehjaelp";
        public const string StaffPath = "mod-staben";
        public const string PrivacyPath = "privatlivspolitik";
        public const string ContactPath = "kontakt-os";

        public static readonly string[] PracticalInfoChildPaths = ["tilmelding", "aktivitetskatalog", FaqPath, "priser-og-betaling", "transport-og-bus", SafetyPath];

        public static readonly List<SiteMenuItem> MenuItems =
        [
            new("Forside", ""),
            new("Tilmelding", "tilmelding"),
            new("Program", ProgramPath),
            new(PracticalInfoTitle, PracticalInfoPath),
            new("Nyt fra lejren", "nyt"),
            new("Mød staben", StaffPath),
            new("Kontakt os", ContactPath)
        ];

        public static readonly SiteLinkCard Staff = new("Mød staben", "Hvem står for hvad i hovedstaben.", StaffPath, "staben");
        public static readonly SiteLinkCard Faq = new("HQ FAQ", "Brugere, glemt kode og hvad vi bruger jeres data til.", FaqPath, "spørgsmål");
        public static readonly SiteLinkCard Contact = new("Kontakt os", "Skriv til lejrens mail med spørgsmål.", ContactPath, "kontakt");

        public static readonly List<SiteLinkGroup> PracticalInfoGroups =
        [
            new("Før lejren",
            [
                new("Tilmelding", "Meld gruppen, spejderne og aktiviteterne til på HQ.", "tilmelding", "tilmelding"),
                new("Aktivitetskatalog", "Find patruljens favoritter.", "aktivitetskatalog", "aktiviteter"),
                Faq,
                new("Priser og betaling", "Hvad det koster, og hvordan gruppen betaler.", "priser-og-betaling", "priser")
            ]),
            new("Under lejren",
            [
                new("Transport og bus", "Sådan kommer I til og fra Tydal.", "transport-og-bus", "transport"),
                new("Program", "Dag for dag fra ankomst til afrejse.", ProgramPath, "program"),
                new("Lejrområdet", "Kort over lejren, og hvor I bor.", "lejromradet", "kort", true),
                new("Sikkerhed og førstehjælp", "Hvad I gør, hvis uheldet er ude.", SafetyPath, "sikkerhed", true)
            ]),
            new("Kontakt og nyt",
            [
                new("Nyt fra lejren", "De seneste opslag fra staben.", "nyt", "nyheder"),
                Staff,
                Contact,
                new("DS28 HQ", "Log ind, og tilmeld jer.", null, "log-ind")
            ])
        ];

        public static readonly List<SiteLinkCard> FooterLinks =
        [
            new(PracticalInfoTitle, "", PracticalInfoPath, ""),
            new("Tilmelding", "", "tilmelding", ""),
            Faq,
            Contact,
            new("Privatlivspolitik", "", PrivacyPath, "", true),
            new("Cookiepolitik", "", "cookiepolitik", "", true)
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
