using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PractiMed.Api.DTOs;

namespace PractiMed.Api.Filters;

/// <summary>
/// Requires a valid antiforgery token (the X-CSRF-TOKEN header) on a state-changing action.
/// API-only MVC does not register the view-based ValidateAntiForgeryToken filter, so this validates
/// through IAntiforgery directly and answers with the API's Arabic error shape.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireAntiforgeryAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new ObjectResult(new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "انتهت صلاحية الجلسة أو أن الطلب غير موثوق. أعد تحميل الصفحة ثم حاول مرة أخرى."))
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        }
    }
}
