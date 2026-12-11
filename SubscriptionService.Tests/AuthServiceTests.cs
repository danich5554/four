using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SubscriptionService.Data;
using SubscriptionService.DTOs;
using SubscriptionService.Models;
using SubscriptionService.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SubscriptionService.Tests;

[TestFixture]
public class AuthServiceTests
{
    private AppDbContext _context = null!;
    private AuthService _service = null!;
    private IConfiguration _configuration = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _context = new AppDbContext(options);

        var configData = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "ThisIsAVerySecureSecretKeyForJwtTokenGeneration1234567890",
            ["Jwt:Issuer"] = "SubscriptionService",
            ["Jwt:Audience"] = "SubscriptionServiceClient"
        };
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        _service = new AuthService(_context, _configuration);
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    [Test]
    public async Task RegisterAsync_NewUser_SucceedsAndHashesPassword()
    {
        var request = new RegisterRequest
        {
            Email = "  Test@Example.COM  ",
            Password = "password123"
        };

        var user = await _service.RegisterAsync(request);

        Assert.That(user, Is.Not.Null);
        Assert.That(user!.Email, Is.EqualTo("test@example.com"));
        Assert.That(user.PasswordHash, Is.Not.EqualTo("password123"));
        Assert.That(user.PasswordHash, Is.Not.Empty);

        var stored = await _context.Users.FirstAsync();
        Assert.That(stored.Email, Is.EqualTo("test@example.com"));
    }

    [Test]
    public async Task RegisterAsync_DuplicateEmail_ReturnsNull()
    {
        var request = new RegisterRequest { Email = "a@test.com", Password = "password123" };
        await _service.RegisterAsync(request);

        var second = await _service.RegisterAsync(request);
        Assert.That(second, Is.Null);
    }

    [Test]
    public async Task ValidateCredentialsAsync_Valid_ReturnsUser()
    {
        var reg = new RegisterRequest { Email = "user@test.com", Password = "secret123" };
        await _service.RegisterAsync(reg);

        var login = new LoginRequest { Email = "USER@test.com", Password = "secret123" };
        var user = await _service.ValidateCredentialsAsync(login);

        Assert.That(user, Is.Not.Null);
        Assert.That(user!.Email, Is.EqualTo("user@test.com"));
    }

    [Test]
    public async Task ValidateCredentialsAsync_WrongPassword_ReturnsNull()
    {
        await _service.RegisterAsync(new RegisterRequest { Email = "user@test.com", Password = "secret123" });

        var user = await _service.ValidateCredentialsAsync(
            new LoginRequest { Email = "user@test.com", Password = "wrong" });
        Assert.That(user, Is.Null);
    }

    [Test]
    public async Task ValidateCredentialsAsync_UnknownEmail_ReturnsNull()
    {
        var user = await _service.ValidateCredentialsAsync(
            new LoginRequest { Email = "ghost@test.com", Password = "any" });
        Assert.That(user, Is.Null);
    }

    [Test]
    public void GenerateToken_ContainsExpectedClaimsAndExpiry()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "token@test.com"
        };

        var tokenString = _service.GenerateToken(user);
        Assert.That(tokenString, Is.Not.Empty);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(tokenString);

        Assert.That(token.Issuer, Is.EqualTo("SubscriptionService"));
        Assert.That(token.Audiences, Does.Contain("SubscriptionServiceClient"));

        var idClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier || c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
        Assert.That(idClaim, Is.Not.Null);
        Assert.That(idClaim!.Value, Is.EqualTo(user.Id.ToString()));

        var emailClaim = token.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email || c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress");
        Assert.That(emailClaim, Is.Not.Null);
        Assert.That(emailClaim!.Value, Is.EqualTo(user.Email));

        // Expiry ~2 hours
        var expectedMin = DateTime.UtcNow.AddHours(1.9);
        var expectedMax = DateTime.UtcNow.AddHours(2.1);
        Assert.That(token.ValidTo, Is.InRange(expectedMin, expectedMax));
    }
}
