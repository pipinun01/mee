using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Portfolio.Web.Pages;

public sealed class NotFoundModel : PageModel
{
    public void OnGet() => Response.StatusCode = StatusCodes.Status404NotFound;
}
