using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

/// <summary>SC-008 and FR-035, against a real SQLite file in WAL mode.</summary>
public sealed class ConcurrencyTests(FileDatabaseOrderApiFactory factory) : IClassFixture<FileDatabaseOrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task FiftySimultaneousCreations_AreAllStoredWithoutDuplicates()
    {
        var customer = $"conc-{Guid.NewGuid():N}"[..24];

        var responses = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ =>
            _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(customerId: customer))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var created = await Task.WhenAll(responses.Select(r => r.ReadAsAsync<OrderDetailsDto>()));
        Assert.Equal(50, created.Select(o => o.Id).Distinct().Count());
        var page = await (await _client.GetAsync($"/api/orders?customerId={customer}&pageSize=100"))
            .ReadAsAsync<PagedDto<OrderSummaryDto>>();
        Assert.Equal(50, page.TotalItems);
    }

    [Fact]
    public async Task SimultaneousCancelAndShip_OnlyOneIsAppliedAndHistoryStaysConsistent()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var order = await _client.CreateOrderAsync();
            foreach (var status in new[] { "PaymentApproved", "Picking" })
            {
                await _client.PostJsonAsync($"/api/orders/{order.Id}/status-transitions", new { targetStatus = status, responsible = "op" });
            }

            var results = await Task.WhenAll(
                _client.PostJsonAsync($"/api/orders/{order.Id}/cancellation", new { reason = "desistência", responsible = "atendente" }),
                _client.PostJsonAsync($"/api/orders/{order.Id}/status-transitions", new { targetStatus = "Shipped", responsible = "expedicao" }));

            Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.UnprocessableEntity);
            var final = await (await _client.GetAsync($"/api/orders/{order.Id}")).ReadAsAsync<OrderDetailsDto>();
            Assert.Equal(4, final.StatusHistory.Count);
            Assert.Equal(final.Status, final.StatusHistory[^1].NewStatus);
            Assert.Equal("Picking", final.StatusHistory[^1].PreviousStatus);
        }
    }
}
