using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OrchardCore.Users;
using OrchardCore.Users.Models;
using System.Security.Claims;

namespace OrchardCoreContrib.Users.Services.Tests;

public class UserImpersonationServiceTests
{
    private readonly IServiceProvider _serviceProvider;

    public UserImpersonationServiceTests()
    {
        var services = new ServiceCollection();

        var userStore = new Mock<IUserStore<IUser>>();
        var userManager = new Mock<UserManager<IUser>>(
            userStore.Object,
            Mock.Of<IOptions<IdentityOptions>>(),
            Mock.Of<IPasswordHasher<IUser>>(),
            Array.Empty<IUserValidator<IUser>>(),
            Array.Empty<IPasswordValidator<IUser>>(),
            Mock.Of<ILookupNormalizer>(),
            Mock.Of<IdentityErrorDescriber>(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<ILogger<UserManager<IUser>>>());

        var claimsFactoryMock = new Mock<IUserClaimsPrincipalFactory<IUser>>();

        var signInManagerMock = new Mock<SignInManager<IUser>>(
            userManager.Object,
            Mock.Of<IHttpContextAccessor>(),
            claimsFactoryMock.Object,
            Mock.Of<IOptions<IdentityOptions>>(),
            Mock.Of<ILogger<SignInManager<IUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<IUser>>());

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity())
        };

        var authenticationServiceMock = new Mock<IAuthenticationService>();

        authenticationServiceMock
            .Setup(service => service.SignInAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);

        var httpContextAccessor = new Mock<IHttpContextAccessor>();

        httpContextAccessor.Setup(accessor => accessor.HttpContext)
            .Returns(httpContext);

        services.AddLogging();

        services.AddSingleton(authenticationServiceMock.Object);
        services.AddSingleton(httpContextAccessor.Object);

        services.AddScoped<Mock<UserManager<IUser>>>(sp => userManager);
        services.AddScoped<UserManager<IUser>>(sp => userManager.Object);
        services.AddScoped<Mock<SignInManager<IUser>>>(sp => signInManagerMock);
        services.AddScoped<SignInManager<IUser>>(sp => signInManagerMock.Object);
        services.AddScoped<IUserImpersonationService, UserImpersonationService>();

        _serviceProvider = services.BuildServiceProvider();

        httpContext.RequestServices = _serviceProvider;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ImpersonateUserAsync_MissingTargetUserId_ThrowsArgumentException(string targetUserId)
    {
        // Arrange
        var impersonationService = _serviceProvider.GetRequiredService<IUserImpersonationService>();

        // Act & Assert
        await Assert.ThrowsAnyAsync<ArgumentException>(() => impersonationService.ImpersonateUserAsync(targetUserId));
    }

    [Fact]
    public async Task ImpersonateUserAsync_TargetUserNotFound_ThrowsException()
    {
        // Arrange
        var impersonationService = _serviceProvider.GetRequiredService<IUserImpersonationService>();
        var userManager = _serviceProvider.GetRequiredService<Mock<UserManager<IUser>>>();

        userManager.Setup(m => m.FindByIdAsync("missing-user"))
            .ReturnsAsync((User)null);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => impersonationService.ImpersonateUserAsync("missing-user"));

        Assert.Equal("Target user not found.", exception.Message);
    }

    [Fact]
    public async Task ImpersonateUserAsync_ValidTarget_SignsInImpersonatedUser()
    {
        // Arrange
        var impersonationService = _serviceProvider.GetRequiredService<IUserImpersonationService>();
        var userManager = _serviceProvider.GetRequiredService<Mock<UserManager<IUser>>>();
        var signInManager = _serviceProvider.GetRequiredService<Mock<SignInManager<IUser>>>();
        var httpContext = _serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;

        var currentUser = new User { UserId = "original-user" };
        var targetUser = new User { UserId = "target-user" };
        var targetPrincipal = new ClaimsPrincipal(new ClaimsIdentity("TestAuthentication"));

        userManager.Setup(m => m.GetUserAsync(httpContext.User))
            .ReturnsAsync(currentUser);
        userManager.Setup(m => m.FindByIdAsync("target-user"))
            .ReturnsAsync(targetUser);
        signInManager.Setup(m => m.CreateUserPrincipalAsync(targetUser))
            .ReturnsAsync(targetPrincipal);

        // Act
        await impersonationService.ImpersonateUserAsync("target-user");

        // Assert
        Assert.True(targetPrincipal.HasClaim(ClaimTypesExtended.IsImpersonating, bool.TrueString));
        Assert.True(targetPrincipal.HasClaim(ClaimTypesExtended.ImpersonatorNameIdentifier, "original-user"));

        signInManager.Verify(m => m.CreateUserPrincipalAsync(targetUser), Times.Once);

        var authenticationService = httpContext.RequestServices.GetRequiredService<IAuthenticationService>();
        var authenticationServiceMock = Mock.Get(authenticationService);

        authenticationServiceMock.Verify(s => s.SignInAsync(
            httpContext,
            IdentityConstants.ApplicationScheme,
            targetPrincipal,
            It.Is<AuthenticationProperties>(p => !p.IsPersistent)), Times.Once);
    }

    [Fact]
    public async Task RevertImpersonationAsync_NoImpersonatorClaim_DoesNotSignIn()
    {
        // Arrange
        var impersonationService = _serviceProvider.GetRequiredService<IUserImpersonationService>();
        var userManager = _serviceProvider.GetRequiredService<Mock<UserManager<IUser>>>();
        var signInManager = _serviceProvider.GetRequiredService<Mock<SignInManager<IUser>>>();
        var httpContext = _serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;

        // Act
        await impersonationService.RevertImpersonationAsync();

        // Assert
        userManager.Verify(m => m.FindByIdAsync(It.IsAny<string>()), Times.Never);
        signInManager.Verify(m => m.SignInAsync(It.IsAny<IUser>(), false, null), Times.Never);
    }

    [Fact]
    public async Task RevertImpersonationAsync_ImpersonatorFound_SignsInOriginalUser()
    {
        // Arrange
        var impersonationService = _serviceProvider.GetRequiredService<IUserImpersonationService>();
        var userManager = _serviceProvider.GetRequiredService<Mock<UserManager<IUser>>>();
        var signInManager = _serviceProvider.GetRequiredService<Mock<SignInManager<IUser>>>();
        var httpContext = _serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;
        var originalUser = new User { UserId = "original-user" };
        var identity = new ClaimsIdentity();

        identity.AddClaim(new Claim(ClaimTypesExtended.ImpersonatorNameIdentifier, "original-user"));

        httpContext.User = new ClaimsPrincipal(identity);

        userManager.Setup(m => m.FindByIdAsync("original-user"))
            .ReturnsAsync(originalUser);

        signInManager.Setup(m => m.SignInAsync(originalUser, false, null))
            .Returns(Task.CompletedTask);

        // Act
        await impersonationService.RevertImpersonationAsync();

        // Assert
        signInManager.Verify(m => m.SignInAsync(originalUser, false, null), Times.Once);
    }

    [Fact]
    public async Task RevertImpersonationAsync_OriginalUserNotFound_DoesNotSignIn()
    {
        // Arrange
        var impersonationService = _serviceProvider.GetRequiredService<IUserImpersonationService>();
        var userManager = _serviceProvider.GetRequiredService<Mock<UserManager<IUser>>>();
        var signInManager = _serviceProvider.GetRequiredService<Mock<SignInManager<IUser>>>();
        var httpContext = _serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;
        var identity = new ClaimsIdentity();

        identity.AddClaim(new Claim(ClaimTypesExtended.ImpersonatorNameIdentifier, "missing-user"));

        httpContext.User = new ClaimsPrincipal(identity);

        userManager.Setup(m => m.FindByIdAsync("missing-user"))
            .ReturnsAsync((User)null);

        // Act
        await impersonationService.RevertImpersonationAsync();

        // Assert
        signInManager.Verify(m => m.SignInAsync(It.IsAny<User>(), false, null), Times.Never);
    }
}
