using System.Security.Claims;
using backend.Controllers;
using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Exceptions;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Backend.Tests.Controllers;

public class AuthControllerTests
{
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly IAuthenticationService _authentication = Substitute.For<IAuthenticationService>();
    private readonly AuthController _controller;
    private ClaimsPrincipal? _signedInPrincipal;
    private AuthenticationProperties? _signInProperties;

    public AuthControllerTests()
    {
        _uow.Users.Returns(_users);

        _authentication
            .SignInAsync(
                Arg.Any<HttpContext>(),
                Arg.Any<string?>(),
                Arg.Do<ClaimsPrincipal>(p => _signedInPrincipal = p),
                Arg.Do<AuthenticationProperties?>(p => _signInProperties = p))
            .Returns(Task.CompletedTask);

        var requestServices = Substitute.For<IServiceProvider>();
        requestServices.GetService(typeof(IAuthenticationService)).Returns(_authentication);

        _controller = new AuthController(new AuthService(_uow, _passwordHasher))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = requestServices }
            }
        };
    }

    [Fact]
    public async Task Register_ValidRequest_SignsInNewUserAndReturnsCreated()
    {
        var result = await _controller.Register(
            new RegisterRequest(" alice ", "Secret123", "alice@mif.com"), CancellationToken.None);

        var status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);
        Assert.NotNull(_signedInPrincipal);
        Assert.Equal("alice", _signedInPrincipal.Identity?.Name);
        Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, _signedInPrincipal.Identity?.AuthenticationType);
        Assert.True(_signInProperties?.IsPersistent);
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorizedWithoutSigningIn()
    {
        var alice = new User { Username = "alice" };
        alice.HashedPassword = _passwordHasher.HashPassword(alice, "Secret123");
        _users.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(alice);

        var ex = await Assert.ThrowsAsync<AppException>(
            () => _controller.Login(new LoginRequest("alice", "WrongPass1"), CancellationToken.None));

        Assert.Equal(StatusCodes.Status401Unauthorized, ex.StatusCode);
        Assert.Empty(_authentication.ReceivedCalls());
    }

    [Fact]
    public async Task Login_CorrectPassword_SignsInUserAndReturnsOk()
    {
        var alice = new User { Username = "alice" };
        alice.HashedPassword = _passwordHasher.HashPassword(alice, "Secret123");
        _users.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(alice);

        var result = await _controller.Login(new LoginRequest("alice", "Secret123"), CancellationToken.None);

        Assert.IsType<OkResult>(result);
        Assert.Single(_authentication.ReceivedCalls());
        Assert.NotNull(_signedInPrincipal);
        Assert.Equal("alice", _signedInPrincipal.Identity?.Name);
        Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, _signedInPrincipal.Identity?.AuthenticationType);
        Assert.True(_signInProperties?.IsPersistent);
    }

    [Fact]
    public void Me_WithoutSignedInUser_ReturnsOkWithNullUsername()
    {
        var result = _controller.Me();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(new UserResponse(null), ok.Value);
    }
}
