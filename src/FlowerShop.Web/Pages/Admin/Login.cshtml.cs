using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlowerShop.Web.Pages.Admin;

/// <summary>
/// Minimal password gate for the admin area. The password is read from
/// configuration (<c>Admin:Password</c>) and defaults to "admin123" for the
/// demo. This is intentionally lightweight — swap for ASP.NET Core Identity
/// for a production deployment.
/// </summary>
public class LoginModel : PageModel
{
    private readonly IConfiguration _config;
    public LoginModel(IConfiguration config) => _config = config;

    [BindProperty] public string Password { get; set; } = string.Empty;
    public string? Error { get; set; }

    public IActionResult OnGet()
    {
        if (HttpContext.Session.GetString(AdminPageModel.SessionKey) == "true")
            return RedirectToPage("/Admin/Index");
        return Page();
    }

    public IActionResult OnPost()
    {
        var expected = _config["Admin:Password"] ?? "admin123";
        if (Password == expected)
        {
            HttpContext.Session.SetString(AdminPageModel.SessionKey, "true");
            return RedirectToPage("/Admin/Index");
        }
        Error = "Incorrect password. Please try again.";
        return Page();
    }
}
