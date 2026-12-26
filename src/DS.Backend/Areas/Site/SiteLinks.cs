using DS.Domain;
using Microsoft.Extensions.Options;

namespace DS.Backend.Areas.Site
{
    public class SiteLinks(IOptions<DSSettings> settings)
    {
        public const string CampAddress = "Tydal 1, 24852 Eggebek, Tyskland";
        public const string Mail = "distriktsommerlejr@gmail.com";

        private const string DefaultHqUrl = "https://hq.distriktssommerlejr.dk";

        public string Hq => string.IsNullOrWhiteSpace(settings.Value.PublicBaseUrl) ? DefaultHqUrl : settings.Value.PublicBaseUrl;

        public string PublicFile(Guid? publicId)
        {
            return $"{Hq}/api/v1/files/public/{publicId}";
        }

        public string For(SiteLinkCard card)
        {
            return card.Path == null ? Hq : "/" + card.Path;
        }
    }
}
