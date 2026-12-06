using OrchardCore.Users.Models;

namespace OrchardCoreContrib.Users.ViewModels;

public class AdminUserImpersonateViewModel
{
    public User User { get; set; }

    public bool IsImpersonating { get; set; }
}
