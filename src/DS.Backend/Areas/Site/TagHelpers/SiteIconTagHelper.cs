using Microsoft.AspNetCore.Razor.TagHelpers;

namespace DS.Backend.Areas.Site.TagHelpers
{
    [HtmlTargetElement("site-icon", TagStructure = TagStructure.WithoutEndTag)]
    public class SiteIconTagHelper : TagHelper
    {
        private const string SpritePath = "/site/img/ikoner.svg";

        public string Name { get; set; }
        public int Size { get; set; } = 24;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "svg";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", "ik");
            output.Attributes.SetAttribute("width", Size);
            output.Attributes.SetAttribute("height", Size);
            output.Attributes.SetAttribute("aria-hidden", "true");
            output.Content.SetHtmlContent($"<use href=\"{SpritePath}#{Name}\"/>");
        }
    }
}
