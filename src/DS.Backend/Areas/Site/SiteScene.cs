namespace DS.Backend.Areas.Site
{
    public record SiteHouse(string Partial, string ViewBox, bool Wide = false);

    public record SiteStreetHouse(string Partial, string Title, string Path, string ViewBox, string SignPosition);

    public record SiteCrumb(string Title, string Href);

    public enum SiteSceneKind
    {
        Street,
        Landscape,
        Night
    }

    public class SiteScene
    {
        public const string Key = "Scene";
        public static readonly SiteCrumb FrontPage = new("Forside", "/");
        public static readonly SiteCrumb PracticalInfo = new(SiteNavigation.PracticalInfoTitle, "/" + SiteNavigation.PracticalInfoPath);
        public static readonly SiteCrumb News = new("Nyt fra lejren", "/nyt");

        public string Title { get; init; }
        public string Lead { get; init; }
        public SiteHouse House { get; init; }
        public SiteSceneKind Kind { get; init; } = SiteSceneKind.Street;
        public List<SiteCrumb> Crumbs { get; init; } = [FrontPage];
        public bool TitleIsHeading { get; init; } = true;
    }

    public static class SiteHouses
    {
        public static readonly SiteHouse Barn = new("_Stald", "0 555 340 447");
        public static readonly SiteHouse TownHall = new("_Rådhus", "305 555 340 447");
        public static readonly SiteHouse Sheriff = new("_Sheriff", "570 555 340 447");
        public static readonly SiteHouse Saloon = new("_Saloon", "850 555 340 447");
        public static readonly SiteHouse Newspaper = new("_Tidende", "1140 555 340 447");
        public static readonly SiteHouse Bank = new("_Bank", "1380 555 340 447");
        public static readonly SiteHouse Station = new("_Station", "1090 625 810 387", true);
        public static readonly SiteHouse NoticeBoard = new("_Opslagstavle", "0 0 620 420", true);
        public static readonly SiteHouse FireBell = new("_Brandklokke", "34 114 132 138");

        public static readonly List<SiteStreetHouse> Street =
        [
            new(Barn.Partial, "Transport og bus", "transport-og-bus", "-15 555 370 473", "8.85%"),
            new(TownHall.Partial, "Mød staben", SiteNavigation.StaffPath, "290 555 370 473", "24.74%"),
            new(Sheriff.Partial, "Aktiviteter", "aktivitetskatalog", "555 555 370 473", "38.54%"),
            new(Saloon.Partial, SiteNavigation.PracticalInfoTitle, SiteNavigation.PracticalInfoPath, "835 555 370 473", "53.12%"),
            new(Newspaper.Partial, "Nyt fra lejren", "nyt", "1125 555 370 473", "68.23%"),
            new(Bank.Partial, "Priser og betaling", "priser-og-betaling", "1365 555 370 473", "80.73%")
        ];
    }
}
