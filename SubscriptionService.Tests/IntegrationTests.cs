using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SubscriptionService.Data;

namespace SubscriptionService.Tests;

[TestFixture]
public class IntegrationTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        var dbName = "TestDb_" + Guid.NewGuid().ToString("N");

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("environment", "Testing");

                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                    if (descriptor != null)
                        services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(dbName);
                    });
                });
            });

        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [TearDown]
    public void TearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private async Task<(string token, Guid userId)> RegisterAndLoginAsync(
        string email = "test@example.com",
        string password = "password123")
    {
        var regResponse = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password
        });

        Assert.That(regResponse.StatusCode,
            Is.EqualTo(HttpStatusCode.Created).Or.EqualTo(HttpStatusCode.Conflict),
            await regResponse.Content.ReadAsStringAsync());

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password
        });

        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), loginContent);

        var loginBody = JsonSerializer.Deserialize<JsonElement>(loginContent);
        var token = loginBody.GetProperty("token").GetString()!;
        var userId = loginBody.GetProperty("userId").GetGuid();

        return (token, userId);
    }

    private void SetAuth(string token)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    [Test]
    public async Task Register_Valid_Returns201()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "newuser@example.com",
            password = "password123"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            await response.Content.ReadAsStringAsync());

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(body.GetProperty("email").GetString(), Is.EqualTo("newuser@example.com"));
    }

    [Test]
    public async Task Register_Duplicate_Returns409()
    {
        var email = "dup@example.com";
        var password = "password123";

        var first = await _client.PostAsJsonAsync("/api/auth/register", new { email, password });
        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            await first.Content.ReadAsStringAsync());

        var second = await _client.PostAsJsonAsync("/api/auth/register", new { email, password });
        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
            await second.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task Register_InvalidEmail_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "not-an-email",
            password = "password123"
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Register_ShortPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "short@example.com",
            password = "short"
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Login_Valid_ReturnsToken()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "login@example.com",
            password = "password123"
        });

        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "login@example.com",
            password = "password123"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
            await response.Content.ReadAsStringAsync());

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(body.GetProperty("token").GetString(), Is.Not.Empty);
    }

    [Test]
    public async Task Login_WrongPassword_Returns401()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "wrong@example.com",
            password = "password123"
        });

        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "wrong@example.com",
            password = "bad"
        });
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Subscriptions_WithoutAuth_Returns401()
    {
        var response = await _client.GetAsync("/api/subscriptions");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task CreateSubscription_Valid_Returns201()
    {
        var (token, _) = await RegisterAndLoginAsync("sub@example.com");
        SetAuth(token);

        var response = await _client.PostAsJsonAsync("/api/subscriptions", new
        {
            serviceName = "Netflix",
            price = 599.00m,
            currency = "RUB",
            billingPeriod = "monthly",
            nextPaymentDate = "2026-12-15",
            isActive = true
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            await response.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task CreateSubscription_InvalidCurrency_Returns400()
    {
        var (token, _) = await RegisterAndLoginAsync("cur@example.com");
        SetAuth(token);

        var response = await _client.PostAsJsonAsync("/api/subscriptions", new
        {
            serviceName = "Netflix",
            price = 10m,
            currency = "USD",
            billingPeriod = "monthly",
            nextPaymentDate = "2026-12-15",
            isActive = true
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task FullFlow_CreateListAnalyticsPayment()
    {
        var (token, _) = await RegisterAndLoginAsync("flow@example.com");
        SetAuth(token);

        var createResp = await _client.PostAsJsonAsync("/api/subscriptions", new
        {
            serviceName = "Spotify",
            price = 169.00m,
            currency = "RUB",
            billingPeriod = "monthly",
            nextPaymentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)).ToString("yyyy-MM-dd"),
            isActive = true
        });

        Assert.That(createResp.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            await createResp.Content.ReadAsStringAsync());

        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var subId = created.GetProperty("id").GetGuid();

        var listResp = await _client.GetAsync("/api/subscriptions");
        Assert.That(listResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var list = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(list.GetArrayLength(), Is.EqualTo(1));

        var analyticsResp = await _client.GetAsync("/api/analytics/expenses");
        Assert.That(analyticsResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var analytics = await analyticsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(analytics.GetProperty("monthlyExpenses").GetDecimal(), Is.EqualTo(169.00m));

        var upcomingResp = await _client.GetAsync("/api/payments/upcoming?days=30");
        Assert.That(upcomingResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var payResp = await _client.PostAsJsonAsync("/api/payments", new
        {
            subscriptionId = subId,
            amount = 169.00m
        });
        Assert.That(payResp.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            await payResp.Content.ReadAsStringAsync());

        var histResp = await _client.GetAsync("/api/payments/history");
        Assert.That(histResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var hist = await histResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(hist.GetArrayLength(), Is.EqualTo(1));

        var delResp = await _client.DeleteAsync($"/api/subscriptions/{subId}");
        Assert.That(delResp.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task DeleteSubscription_NoPayments_Succeeds()
    {
        var (token, _) = await RegisterAndLoginAsync("del@example.com");
        SetAuth(token);

        var createResp = await _client.PostAsJsonAsync("/api/subscriptions", new
        {
            serviceName = "Temp",
            price = 10m,
            currency = "RUB",
            billingPeriod = "monthly",
            nextPaymentDate = "2027-01-01",
            isActive = true
        });

        Assert.That(createResp.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            await createResp.Content.ReadAsStringAsync());

        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var subId = created.GetProperty("id").GetGuid();

        var delResp = await _client.DeleteAsync($"/api/subscriptions/{subId}");
        Assert.That(delResp.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }
}
