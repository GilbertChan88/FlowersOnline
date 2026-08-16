using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlowerShop.Web.Pages.Admin;

/// <summary>
/// Base for every page under <c>/Admin</c>. Implements a page filter that
/// redirects unauthenticated visitors to the admin login. The login page
/// itself does NOT inherit from this class.
/// </summary>
public abstract class AdminPageModel : PageModel
{
    public const string SessionKey = "IsAdmin";

    public override Task OnPageHandlerExecutionAsync(
        PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var isAdmin = context.HttpContext.Session.GetString(SessionKey) == "true";
        if (!isAdmin)
        {
            context.Result = new RedirectToPageResult("/Admin/Login");
            return Task.CompletedTask;
        }
        return next();
    }
}
