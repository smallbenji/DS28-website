using Ganss.Xss;

namespace DS.Application.Services.Site
{
    public static class SiteHtmlSanitizer
    {
        private static readonly string[] AllowedTags =
        [
            "p", "br", "h2", "h3", "h4", "strong", "b", "em", "i", "u", "s",
            "a", "ul", "ol", "li", "blockquote", "code", "pre", "hr",
            "img", "figure", "figcaption",
            "table", "thead", "tbody", "tr", "th", "td"
        ];

        private static readonly string[] AllowedAttributes = ["href", "src", "alt", "title", "width", "height", "colspan", "rowspan"];

        private static readonly string[] AllowedSchemes = ["http", "https", "mailto", "tel"];

        private static readonly string[] UriAttributes = ["href", "src"];

        public static string Sanitize(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";

            var options = HtmlSanitizerOptions.Empty();
            options.AllowedTags.UnionWith(AllowedTags);
            options.AllowedAttributes.UnionWith(AllowedAttributes);
            options.AllowedSchemes.UnionWith(AllowedSchemes);
            options.UriAttributes.UnionWith(UriAttributes);

            return new HtmlSanitizer(options).Sanitize(html).Trim();
        }
    }
}
