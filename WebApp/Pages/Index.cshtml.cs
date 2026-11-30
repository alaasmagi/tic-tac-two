using Contracts.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class IndexModel : PageModel
{
    private const int MaxUsernameLength = 128;
    private readonly IAppUserService _appUserService;

    [BindProperty]
    public string Username { get; set; } = default!;

    public IndexModel(IAppUserService appUserService)
    {
        _appUserService = appUserService;
    }

    public void OnGet()
    {
    }

    // TODO(keycloak): the username login creates or reuses an AppUser by display name; replace with Keycloak sign-in.
    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrEmpty(Username) || Username.Length > MaxUsernameLength)
        { 
            return Page();
        }

        var user = await _appUserService.UpsertByDisplayNameAsync(Username);
        if (!user.Successful)
        {
            return Page();
        }

        CurrentUser.SignIn(HttpContext.Session, user.Value!.Id, user.Value.DisplayName);
        return RedirectToPage("ShowGames", new { message = string.Empty });
    }
}
