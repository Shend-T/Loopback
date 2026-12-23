using backend.Auth;
using backend.Data;
using backend.DTOs.Auth;
using backend.Services.Auth;
using backend.Services.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace backend.Tests;

public class AuthServiceTests
{
    private static AuthService CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Secret"] = "NaTAR8eOrUEYAzH0d3C9Ggh62pWSWkrs",
                    ["Jwt:Issuer"] = "test",
                    ["Jwt:Audience"] = "test",
                    ["Jwt:AccessTokenExpiryMinutes"] = "15",
                }
            )
            .Build();

        return new AuthService(
            new AppDbContext(options),
            new TokenService(config),
            Options.Create(new SecurityOptions())
        );
    }

    [Fact]
    public async Task Register_ThenRefresh_ReturnsNewToken()
    {
        var service = CreateService();

        var first = await service.RegisterAsync(
            new RegisterRequest("Acme", "a@acme.com", "password123"),
            default
        );
        var second = await service.RefreshAsync(new RefreshRequest(first.RefreshToken), default);

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
    }
}
