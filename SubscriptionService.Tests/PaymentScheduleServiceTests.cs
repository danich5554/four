using SubscriptionService.Models;
using SubscriptionService.Services;

namespace SubscriptionService.Tests;

[TestFixture]
public class PaymentScheduleServiceTests
{
    private PaymentScheduleService _service = null!;
    private DateOnly _today;

    [SetUp]
    public void SetUp()
    {
        _service = new PaymentScheduleService();
        _today = new DateOnly(2026, 12, 2);
    }

    [Test]
    public void GetUpcomingPayments_DaysNegative_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.GetUpcomingPayments(Array.Empty<Subscription>(), _today, -1));
    }

    [Test]
    public void GetUpcomingPayments_DaysOver365_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.GetUpcomingPayments(Array.Empty<Subscription>(), _today, 366));
    }

    [Test]
    public void GetUpcomingPayments_DaysZero_IncludesToday()
    {
        var subs = new[]
        {
            new Subscription
            {
                IsActive = true,
                NextPaymentDate = _today,
                ServiceName = "A",
                Price = 10
            },
            new Subscription
            {
                IsActive = true,
                NextPaymentDate = _today.AddDays(1),
                ServiceName = "B",
                Price = 20
            }
        };

        var result = _service.GetUpcomingPayments(subs, _today, 0).ToList();
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].ServiceName, Is.EqualTo("A"));
    }

    [Test]
    public void GetUpcomingPayments_FiltersInactiveAndOutOfRange()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(5), ServiceName = "InRange", Price = 1 },
            new Subscription { IsActive = false, NextPaymentDate = _today.AddDays(5), ServiceName = "Inactive", Price = 2 },
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(40), ServiceName = "TooFar", Price = 3 },
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(-1), ServiceName = "Past", Price = 4 }
        };

        var result = _service.GetUpcomingPayments(subs, _today, 30).ToList();
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].ServiceName, Is.EqualTo("InRange"));
    }

    [Test]
    public void GetUpcomingPayments_SortsByDateThenName()
    {
        var subs = new[]
        {
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(2), ServiceName = "B", Price = 1 },
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(1), ServiceName = "Z", Price = 2 },
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(1), ServiceName = "A", Price = 3 },
            new Subscription { IsActive = true, NextPaymentDate = _today.AddDays(3), ServiceName = "C", Price = 4 }
        };

        var result = _service.GetUpcomingPayments(subs, _today, 30).ToList();
        Assert.That(result.Select(s => s.ServiceName).ToArray(),
            Is.EqualTo(new[] { "A", "Z", "B", "C" }));
    }

    [Test]
    public void GetUpcomingPayments_BoundaryDays365_IncludesEnd()
    {
        var end = _today.AddDays(365);
        var subs = new[]
        {
            new Subscription { IsActive = true, NextPaymentDate = end, ServiceName = "End", Price = 1 },
            new Subscription { IsActive = true, NextPaymentDate = end.AddDays(1), ServiceName = "After", Price = 2 }
        };

        var result = _service.GetUpcomingPayments(subs, _today, 365).ToList();
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].ServiceName, Is.EqualTo("End"));
    }

    [Test]
    public void GetUpcomingPayments_Empty_ReturnsEmpty()
    {
        var result = _service.GetUpcomingPayments(Array.Empty<Subscription>(), _today, 30);
        Assert.That(result, Is.Empty);
    }
}
