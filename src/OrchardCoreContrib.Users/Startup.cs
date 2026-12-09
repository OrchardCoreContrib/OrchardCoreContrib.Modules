using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Users.Models;
using OrchardCoreContrib.Avatars;
using OrchardCoreContrib.Users.Drivers;
using OrchardCoreContrib.Users.Services;

namespace OrchardCoreContrib.Users;

/// <summary>
/// Represents an entry point to register the impersonation required services.
/// </summary>
/// <remarks>
/// Initializes a new instance of <see cref="ImpersonationStartup"/>.
/// </remarks>
[Feature("OrchardCoreContrib.Users.Impersonation")]
public class ImpersonationStartup : StartupBase
{
    /// <inheritdoc/>
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IShapeTableProvider, NavigationShapeTableProvider>();

        services.AddScoped<INavigationProvider, AdminMenu>();
        services.AddScoped<IDisplayDriver<User>, ImpersonationDisplayDriver>();
        services.AddScoped<IUserImpersonationService, UserImpersonationService>();

        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(10);
            options.OnRefreshingPrincipal = context =>
            {
                var impersonatorNameClaim = context.CurrentPrincipal.FindFirst(ClaimTypesExtended.ImpersonatorNameIdentifier);
                var isImpersonatingClaim = context.CurrentPrincipal.FindFirst(ClaimTypesExtended.IsImpersonating);
                if (impersonatorNameClaim != null && isImpersonatingClaim?.Value == "true")
                {
                    context.NewPrincipal.Identities.First().AddClaim(impersonatorNameClaim);
                    context.NewPrincipal.Identities.First().AddClaim(isImpersonatingClaim);
                }

                return Task.FromResult(0);
            };
        });
    }
}

/// <summary>
/// Represents an entry point to register the user avatar required services.
/// </summary>
[Feature("OrchardCoreContrib.Users.Avatar")]
public class UserAvatarStartup(IShellConfiguration shellConfiguration) : StartupBase
{

    /// <inheritdoc/>
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IAvatarService, DefaultAvatarService>();

        services.Configure<AvatarOptions>(shellConfiguration.GetSection("OrchardCoreContrib_Users_AvatarOptions"));
    }
}
