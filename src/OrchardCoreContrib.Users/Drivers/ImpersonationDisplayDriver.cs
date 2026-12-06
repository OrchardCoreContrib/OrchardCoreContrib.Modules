using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Modules;
using OrchardCore.Users.Models;
using OrchardCoreContrib.Users.Extensions;
using OrchardCoreContrib.Users.ViewModels;

namespace OrchardCoreContrib.Users.Drivers;

[Feature("OrchardCoreContrib.Users.Impersonation")]
public class ImpersonationDisplayDriver(
    IHttpContextAccessor httpContextAccessor,
    IAuthorizationService authorizationService) : DisplayDriver<User>
{
    private readonly HttpContext _httpContext = httpContextAccessor.HttpContext;

    public async override Task<IDisplayResult> DisplayAsync(User user, BuildDisplayContext context)
    {
        if (!await authorizationService.AuthorizeAsync(_httpContext.User, UsersPermissions.ManageImpersonationSettings))
        {
            return null;
        }

        if(user.UserName == _httpContext.User.Identity.Name)
        {
            return null;
        }

        return Initialize<AdminUserImpersonateViewModel>("ImpersonationButton", model =>
        {
            model.User = user;
            model.IsImpersonating = _httpContext.User.IsImpersonating();
        }).Location(OrchardCoreContribConstants.DisplayType.SummaryAdmin, "Actions:2");
    }
}
