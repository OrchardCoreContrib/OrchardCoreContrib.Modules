using System.Security.Claims;

namespace OrchardCoreContrib.Users.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static bool IsImpersonating(this ClaimsPrincipal user) =>
        user.HasClaim(ClaimTypesExtended.IsImpersonating, bool.TrueString);

    public static string GetImpersonatorId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypesExtended.ImpersonatorNameIdentifier);
}
