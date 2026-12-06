using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.Modules;
using OrchardCore.Users;
using OrchardCoreContrib.Users.Extensions;
using System.Security.Claims;

namespace OrchardCoreContrib.Users.Controllers;

[Authorize]
[Feature("OrchardCoreContrib.Users.Impersonation")]
public class ImpersonationController(
    SignInManager<IUser> signInManager,
    UserManager<IUser> userManager,
    IAuthorizationService authorizationService,
    IOptions<AdminOptions> adminOptions,
    ILogger<ImpersonationController> logger) : Controller
{
    private readonly AdminOptions _adminOptions = adminOptions.Value;

    public async Task<IActionResult> ImpersonateUser(string userId)
    {
        if(string.IsNullOrEmpty(userId))
        {
            return BadRequest();
        }

        if (!await authorizationService.AuthorizeAsync(User, UsersPermissions.ManageImpersonationSettings))
        {
            return Forbid();
        }

        var currentUserId = userManager.GetUserId(User); 
        if (currentUserId is null )
        {
            return BadRequest();
        }

        if(currentUserId == userId || User.IsImpersonating())
        {
            return Forbid();
        }

        var impersonatedUser = await userManager.FindByIdAsync(userId);
        if (impersonatedUser is null)
        {
            return NotFound();
        }

        var impersonatedUserPrincipal = await signInManager.CreateUserPrincipalAsync(impersonatedUser);
        if (impersonatedUserPrincipal.Identity is not ClaimsIdentity impersonatedUserIdentity)
        {
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        AddImpersonationClaims(impersonatedUserIdentity, currentUserId);

        await SignInAsync(impersonatedUserPrincipal);

        logger.LogInformation(1, "User '{0}' logged as '{1}'.", User.Identity.Name, impersonatedUser.UserName);

        return RedirectToAdmin();
    }

    public async Task<IActionResult> EndImpersonatation()
    {
        if (!User.IsImpersonating())
        {
            return Forbid();
        }

        var impersonatorUserId = User.GetImpersonatorId();
        if(string.IsNullOrEmpty(impersonatorUserId))
        {
            await signInManager.SignOutAsync();
            return Unauthorized();
        }

        var impersonatorUser = await userManager.FindByIdAsync(impersonatorUserId);
        if (impersonatorUser is null)
        {
            await signInManager.SignOutAsync();
            return Unauthorized();
        }

        var impersonatorUserPrincipal = await signInManager.CreateUserPrincipalAsync(impersonatorUser);

        await SignInAsync(impersonatorUserPrincipal);

        logger.LogInformation(1, "Switched back to the '{0}' user.", impersonatorUser.UserName);

        return RedirectToAdmin();
    }

    private static void AddImpersonationClaims(ClaimsIdentity identity,string impersonatorUserId)
    {
        identity.AddClaim(new Claim(ClaimTypesExtended.ImpersonatorNameIdentifier, impersonatorUserId));

        identity.AddClaim(new Claim( ClaimTypesExtended.IsImpersonating, bool.TrueString));           
    }

    private async Task SignInAsync(ClaimsPrincipal principal)
    {
        await signInManager.SignOutAsync();

        await HttpContext.SignInAsync(IdentityConstants.ApplicationScheme,principal);       
    }

    private RedirectResult RedirectToAdmin()
        => Redirect($"~/{_adminOptions.AdminUrlPrefix}");

}
