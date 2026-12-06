using System.Security.Claims;

namespace OrchardCoreContrib.Users.Extensions;

public static class ImpersonationExtensions
{
    public static bool IsImpersonating(this ClaimsPrincipal user) =>
        user.HasClaim(ClaimTypesExtended.IsImpersonating, bool.TrueString);

    public static string? GetImpersonatorId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypesExtended.ImpersonatorNameIdentifier);
}
