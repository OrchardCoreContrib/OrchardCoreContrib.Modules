using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using OrchardCore.Users;
using OrchardCore.Users.Models;
using OrchardCoreContrib.Users.Extensions;
using System.Security.Claims;

namespace OrchardCoreContrib.Users.Services;

public class UserImpersonationService(
    UserManager<IUser> userManager,
    SignInManager<IUser> signInManager,
    IHttpContextAccessor httpContextAccessor,
    ILogger<UserImpersonationService> logger) : IUserImpersonationService
{
    public async Task ImpersonateUserAsync(string targetUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetUserId);

        var httpContext = httpContextAccessor.HttpContext;

        var currentUser = await userManager.GetUserAsync(httpContext.User);
        var targetUser = await userManager.FindByIdAsync(targetUserId) ?? throw new Exception("Target user not found.");

        var principal = await signInManager.CreateUserPrincipalAsync(targetUser);

        var identity = (ClaimsIdentity)principal.Identity;

        identity.AddClaim(new Claim(ClaimTypesExtended.IsImpersonating, bool.TrueString));
        identity.AddClaim(new Claim(ClaimTypesExtended.ImpersonatorNameIdentifier, (currentUser as User).UserId));

        await httpContext.SignInAsync(IdentityConstants.ApplicationScheme, principal, new AuthenticationProperties { IsPersistent = false });

        logger.LogInformation("User '{0}' is now impersonating user '{1}'.", currentUser.UserName, targetUser.UserName);
    }

    public async Task RevertImpersonationAsync()
    {
        var httpContext = httpContextAccessor.HttpContext;

        var originalUserId = httpContext.User.GetImpersonatorId();
        if (originalUserId == null)
        {
            return;
        }

        var originalUser = await userManager.FindByIdAsync(originalUserId);
        if (originalUser == null)
        {
            return;
        }

        await signInManager.SignInAsync(originalUser, isPersistent: false);

        logger.LogInformation("User '{0}' has reverted back to their original identity.", originalUser.UserName);
    }
}
