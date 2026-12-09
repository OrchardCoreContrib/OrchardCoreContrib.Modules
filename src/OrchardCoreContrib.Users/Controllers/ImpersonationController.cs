using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Modules;
using OrchardCore.Users;
using OrchardCoreContrib.Users.Services;

namespace OrchardCoreContrib.Users.Controllers;

[Authorize]
[Feature("OrchardCoreContrib.Users.Impersonation")]
public class ImpersonationController(
    IUserImpersonationService impersonationService,
    UserManager<IUser> userManager,
    IOptions<AdminOptions> adminOptions,
    INotifier notifier,
    IHtmlLocalizer<ImpersonationController> H) : Controller
{
    private readonly AdminOptions _adminOptions = adminOptions.Value;

    [HttpPost("impersonate/{userId}")]
    public async Task<IActionResult> Impersonate(string userId)
    {
        if(string.IsNullOrEmpty(userId))
        {
            return BadRequest();
        }

        await impersonationService.ImpersonateUserAsync(userId);

        var impersonatedUser = await userManager.FindByIdAsync(userId);

        await notifier.InformationAsync(H["You are now impersonating the user '<b>{0}</b>'.", impersonatedUser.UserName]);

        return Redirect($"~/{_adminOptions.AdminUrlPrefix}");
    }

    [HttpPost("impersonate/revert")]
    public async Task<IActionResult> Revert()
    {
        await impersonationService.RevertImpersonationAsync();

        await notifier.InformationAsync(H["You have reverted back to your original user."]);

        return Redirect($"~/{_adminOptions.AdminUrlPrefix}");
    }
}
