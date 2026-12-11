using SubscriptionService.Models;
using SubscriptionService.Services;

namespace SubscriptionService.Tests;

[TestFixture]
public class AnalyticsServiceTests
{
    private AnalyticsService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new AnalyticsService();
    }

    [Test]
    public void CalculateMonthlyExpenses_EmptyList_ReturnsZero()
    {
        var result = _service.CalculateMonthlyExpenses(Array.Empty<Subscription>());
        Assert.That(result, Is.EqualTo(0m));
    }

    [Test]
    public void CalculateMonthlyExpenses_OnlyInactive_ReturnsZero()
    {
        var subs = new[]
        {
            new Subscription { IsActive = false, BillingPeriod = "monthly", Price = 100 },
            new Subscription { IsActive = false, BillingPeriod = "yearly", Price = 1200 }
        };
        var result = _service.CalculateMonthlyExpenses(subs);
        Assert.That(result, Is.EqualTo(0m));
    }

    [Test]
    public void CalculateMonthlyExpenses_MonthlyActive_AddsFullPrice()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "monthly", Price = 299.99m }
        };
        var result = _service.CalculateMonthlyExpenses(subs);
        Assert.That(result, Is.EqualTo(299.99m));
    }

    [Test]
    public void CalculateMonthlyExpenses_YearlyActive_DividesBy12()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "yearly", Price = 1200m }
        };
        var result = _service.CalculateMonthlyExpenses(subs);
        Assert.That(result, Is.EqualTo(100m));
    }

    [Test]
    public void CalculateMonthlyExpenses_Mixed_CorrectTotalAndRounding()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "monthly", Price = 100.005m }, // will be rounded later
            new Subscription { IsActive = true, BillingPeriod = "yearly", Price = 12m },
            new Subscription { IsActive = false, BillingPeriod = "monthly", Price = 999m },
            new Subscription { IsActive = true, BillingPeriod = "monthly", Price = 50m }
        };
        // 100.005 + 12/12=1 + 50 = 151.005 -> round to 151.01 AwayFromZero
        var result = _service.CalculateMonthlyExpenses(subs);
        Assert.That(result, Is.EqualTo(151.01m));
    }

    [Test]
    public void CalculateYearlyExpenses_Empty_ReturnsZero()
    {
        Assert.That(_service.CalculateYearlyExpenses(Array.Empty<Subscription>()), Is.EqualTo(0m));
    }

    [Test]
    public void CalculateYearlyExpenses_MonthlyActive_MultipliesBy12()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "monthly", Price = 10m }
        };
        Assert.That(_service.CalculateYearlyExpenses(subs), Is.EqualTo(120m));
    }

    [Test]
    public void CalculateYearlyExpenses_YearlyActive_AddsFull()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "yearly", Price = 999.99m }
        };
        Assert.That(_service.CalculateYearlyExpenses(subs), Is.EqualTo(999.99m));
    }

    [Test]
    public void CalculateYearlyExpenses_Mixed_Correct()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "monthly", Price = 10m },
            new Subscription { IsActive = true, BillingPeriod = "yearly", Price = 100m },
            new Subscription { IsActive = false, BillingPeriod = "monthly", Price = 50m }
        };
        // 10*12 + 100 = 220
        Assert.That(_service.CalculateYearlyExpenses(subs), Is.EqualTo(220m));
    }

    [Test]
    public void CalculateMonthlyExpenses_UnknownPeriod_Ignores()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, BillingPeriod = "weekly", Price = 50m },
            new Subscription { IsActive = true, BillingPeriod = "monthly", Price = 30m }
        };
        Assert.That(_service.CalculateMonthlyExpenses(subs), Is.EqualTo(30m));
    }
}
