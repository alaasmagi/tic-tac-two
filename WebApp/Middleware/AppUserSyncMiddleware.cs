using Base.Contracts.Authorization;
using Contracts.Application;

namespace WebApp.Middleware;

/// <summary>Creates or refreshes the AppUser of every authenticated request (API and Razor); its id is the token's sub.</summary>
public class AppUserSyncMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICurrentUser currentUser, IAppUserService appUserService)
    {
        if (currentUser.IsAuthenticated && !currentUser.IsService)
        {
            await appUserService.SyncFromTokenAsync(currentUser.Id, currentUser.Name ?? currentUser.Id.ToString());
        }

        await next(context);
    }
}
