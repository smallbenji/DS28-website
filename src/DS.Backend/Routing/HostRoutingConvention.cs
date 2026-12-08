using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Routing;

namespace DS.Backend.Routing
{
    public class HostRoutingConvention(HostSettings hosts) : IControllerModelConvention
    {
        public const string SiteArea = "Site";

        public void Apply(ControllerModel controller)
        {
            var isSite = controller.RouteValues.TryGetValue("area", out var area) && area == SiteArea;
            var host = new HostAttribute(isSite ? hosts.Site : hosts.Hq);

            foreach (var selector in controller.Actions.SelectMany(action => action.Selectors))
            {
                selector.EndpointMetadata.Add(host);
            }
        }
    }
}
