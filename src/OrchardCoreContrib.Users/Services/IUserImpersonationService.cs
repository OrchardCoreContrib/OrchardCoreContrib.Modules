namespace OrchardCoreContrib.Users.Services;

public interface IUserImpersonationService
{
    Task ImpersonateUserAsync(string targetUserId);

    Task RevertImpersonationAsync();
}
