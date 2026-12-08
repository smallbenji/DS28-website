using DS.Domain;
using Microsoft.Extensions.Options;

namespace DS.Backend.Areas.Site
{
    public class SiteLinks(IOptions<DSSettings> settings)
    {
        private const string DefaultHqUrl = "https://hq.distriktssommerlejr.dk";

        public string Hq => string.IsNullOrWhiteSpace(settings.Value.PublicBaseUrl) ? DefaultHqUrl : settings.Value.PublicBaseUrl;

        public string For(SiteLinkCard card)
        {
            return card.Path == null ? Hq : "/" + card.Path;
        }
    }
}
