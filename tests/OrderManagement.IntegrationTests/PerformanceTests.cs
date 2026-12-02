using System.Diagnostics;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Shipping;
using OrderManagement.Domain.ValueObjects;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

/// <summary>
/// SC-007: 95% of queries and listings answer in under 1 second with 100,000 orders.
/// Excluded from the default run: dotnet test --filter "Category=Performance".
/// </summary>
[Trait("Category", "Performance")]
public sealed class PerformanceTests(FileDatabaseOrderApiFactory factory, Xunit.Abstractions.ITestOutputHelper output)
    : IClassFixture<FileDatabaseOrderApiFactory>
{
    private const int OrderCount = 100_000;
    private const int BatchSize = 5_000;
    private const int CustomerCount = 1_000;
    private const int Samples = 50;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(1);

    [Fact]
    public async Task QueriesAndListings_With100kOrders_P95UnderOneSecond()
    {
        var client = factory.CreateClient();
        var orderIds = await SeedOrdersAsync();

        var listTimes = new List<TimeSpan>();
        var getTimes = new List<TimeSpan>();
        for (var i = 0; i < Samples; i++)
        {
            var customer = $"perf-{i % CustomerCount:D4}";
            listTimes.Add(await MeasureAsync(client,
                $"/api/orders?customerId={customer}&status=Created&salesChannel=Web&from=2026-01-01&to=2026-12-31&pageSize=20"));
            listTimes.Add(await MeasureAsync(client, $"/api/orders?status=Created&page={i + 1}&pageSize=100"));
            getTimes.Add(await MeasureAsync(client, $"/api/orders/{orderIds[Random.Shared.Next(orderIds.Count)]}"));
        }

        output.WriteLine($"p95 listagem: {P95(listTimes).TotalMilliseconds:F0} ms; p95 consulta: {P95(getTimes).TotalMilliseconds:F0} ms");
        Assert.True(P95(listTimes) < Limit, $"p95 da listagem: {P95(listTimes).TotalMilliseconds:F0} ms");
        Assert.True(P95(getTimes) < Limit, $"p95 da consulta: {P95(getTimes).TotalMilliseconds:F0} ms");
    }

    private async Task<List<Guid>> SeedOrdersAsync()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var rate = new ShippingRate("SP", Money.From(15.00m), Money.From(300.00m));
        var channels = Enum.GetValues<SalesChannel>();
        var ids = new List<Guid>(OrderCount);

        for (var batchStart = 0; batchStart < OrderCount; batchStart += BatchSize)
        {
            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
            context.ChangeTracker.AutoDetectChangesEnabled = false;
            for (var i = batchStart; i < batchStart + BatchSize; i++)
            {
                clock.Advance(TimeSpan.FromMinutes(5));
                IReadOnlyList<OrderItem> items =
                [
                    OrderItem.Create("SKU-A", 2, 10.00m, "items[0]").Value,
                    OrderItem.Create("SKU-B", 1, 25.50m, "items[1]").Value
                ];
                var pricing = OrderPricingCalculator.Calculate(items, rate).Value;
                // A new address per order: EF Core owned instances cannot be shared between owners.
                var address = ShippingAddress.Create("Rua das Flores", "100", null, "Centro", "São Paulo", "SP", "01001000").Value;
                var order = Order.Create(
                    $"perf-{i % CustomerCount:D4}", channels[i % channels.Length], PaymentMethod.Pix, address, items, pricing, clock).Value;
                context.Orders.Add(order);
                ids.Add(order.Id);
            }

            await context.SaveChangesAsync();
        }

        return ids;
    }

    private static async Task<TimeSpan> MeasureAsync(HttpClient client, string url)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetAsync(url);
        stopwatch.Stop();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return stopwatch.Elapsed;
    }

    private static TimeSpan P95(List<TimeSpan> samples) =>
        samples.Order().ElementAt((int)Math.Ceiling(samples.Count * 0.95) - 1);
}
