using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace CookApp.Api;

// MVC's API Explorer sees controller routes before endpoint groups are applied.
internal sealed class ApiRoutePrefix(string prefix) : IControllerModelConvention
{
    private readonly AttributeRouteModel route = new(new RouteAttribute(prefix));

    public void Apply(ControllerModel controller)
    {
        foreach (var selector in controller.Selectors)
        {
            selector.AttributeRouteModel = AttributeRouteModel.CombineAttributeRouteModel(route, selector.AttributeRouteModel);
        }
    }
}
