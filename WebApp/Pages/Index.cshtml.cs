using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

// Signing in happens at Keycloak (this page requires an authenticated user); afterwards the games list is home.
public class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        return RedirectToPage("ShowGames", new { message = string.Empty });
    }
}
