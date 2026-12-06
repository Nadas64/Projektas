using System.Security.Claims;
using backend.Controllers;
using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Gateways.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Backend.Tests.Controllers;

public class WatchlistControllerTests
{
    private readonly User _user = new() { Id = 1, Username = "alice" };
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IWatchlistRepository _watchlist = Substitute.For<IWatchlistRepository>();
    private readonly WatchlistController _controller;

    public WatchlistControllerTests()
    {
        _users.GetByUsernameAsync("alice").Returns(_user);

        _uow.Users.Returns(_users);
        _uow.Watchlist.Returns(_watchlist);

        var service = new WatchlistService(_uow, Substitute.For<IFinnhubGateway>());
        _controller = new WatchlistController(service);
    }

    [Fact]
    public async Task GetWatchlist_AuthenticatedUser_ReturnsOkWithUsersWatchlist()
    {
        var addedAt = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
        _watchlist.GetByUserAsync(_user.Id).Returns(
        [
            new WatchlistItem
            {
                User = _user,
                Stock = new Stock { Symbol = "AAPL", CompanyName = "Apple Inc" },
                CreatedAt = addedAt
            }
        ]);
        SignIn(new ClaimsIdentity([new Claim(ClaimTypes.Name, "alice")], authenticationType: "Test"));

        var result = await _controller.GetWatchlist(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        var item = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<WatchlistItemResponse>>(ok.Value));
        Assert.Equal(new WatchlistItemResponse("AAPL", "Apple Inc", addedAt), item);
    }

    [Fact]
    public async Task GetWatchlist_WithoutNameClaim_ThrowsInvalidOperationAndSkipsService()
    {
        SignIn(new ClaimsIdentity());

        await Assert.ThrowsAsync<InvalidOperationException>(() => _controller.GetWatchlist(CancellationToken.None));

        await _users.DidNotReceive().GetByUsernameAsync(Arg.Any<string>());
    }

    private void SignIn(ClaimsIdentity identity) =>
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
}
