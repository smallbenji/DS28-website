using Microsoft.AspNetCore.OutputCaching;

namespace DS.Backend.Areas.Site
{
    public static class SiteCacheExtensions
    {
        public static async Task ClearSiteCacheAsync(this IOutputCacheStore store, CancellationToken cancellationToken)
        {
            await store.EvictByTagAsync(SiteOutputCache.Tag, cancellationToken);
        }
    }
}
