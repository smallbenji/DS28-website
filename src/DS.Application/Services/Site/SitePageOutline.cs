using AngleSharp.Html.Parser;

namespace DS.Application.Services.Site
{
    public record SitePageSection(string Id, string Title);

    public record SitePageOutline(string Html, List<SitePageSection> Sections)
    {
        private const string SectionIdPrefix = "afsnit-";

        public static SitePageOutline Create(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return new SitePageOutline("", []);

            var document = new HtmlParser().ParseDocument(html);
            var sections = new List<SitePageSection>();
            foreach (var heading in document.QuerySelectorAll("h2").Where(heading => !string.IsNullOrWhiteSpace(heading.TextContent)))
            {
                heading.Id = $"{SectionIdPrefix}{sections.Count + 1}";
                sections.Add(new SitePageSection(heading.Id, heading.TextContent.Trim()));
            }

            foreach (var table in document.QuerySelectorAll("table"))
            {
                var labels = table.QuerySelectorAll("thead th").Select(cell => cell.TextContent.Trim()).ToList();
                if (labels.Count == 0) continue;

                foreach (var row in table.QuerySelectorAll("tbody tr"))
                {
                    foreach (var (cell, label) in row.Children.Zip(labels))
                    {
                        cell.SetAttribute("data-l", label);
                    }
                }
            }

            return new SitePageOutline(document.Body.InnerHtml, sections);
        }
    }
}
