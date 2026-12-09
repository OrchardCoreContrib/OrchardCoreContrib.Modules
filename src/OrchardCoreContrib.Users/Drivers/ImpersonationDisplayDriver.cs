using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Modules;
using OrchardCore.Users.Models;
using OrchardCore.Users.ViewModels;
using OrchardCoreContrib.Users.Extensions;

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

        if (_httpContext.User.IsImpersonating())
        {
            return null;
        }

        return Initialize<SummaryAdminUserViewModel>("ImpersonationButton", model => model.User = user)
            .Location(OrchardCoreContribConstants.DisplayType.SummaryAdmin, "Actions:2");
    }
}
