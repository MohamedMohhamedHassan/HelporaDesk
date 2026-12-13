using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ServiceCore.Filters;

/// <summary>
/// Applies antiforgery validation to MVC controllers while leaving API clients
/// free to use their existing authentication mechanisms.
/// </summary>
public sealed class MvcAntiforgeryFilter : IAsyncAuthorizationFilter, IOrderedFilter
{
    private readonly IAntiforgery _antiforgery;

    public MvcAntiforgeryFilter(IAntiforgery antiforgery) => _antiforgery = antiforgery;

    public int Order => int.MinValue + 100;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor actionDescriptor
            || !typeof(Controller).IsAssignableFrom(actionDescriptor.ControllerTypeInfo.AsType())
            || HttpMethods.IsGet(context.HttpContext.Request.Method)
            || HttpMethods.IsHead(context.HttpContext.Request.Method)
            || HttpMethods.IsOptions(context.HttpContext.Request.Method)
            || HttpMethods.IsTrace(context.HttpContext.Request.Method))
            return;

        try
        {
            await _antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new AntiforgeryValidationFailedResult();
        }
    }
}
