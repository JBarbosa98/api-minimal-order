using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

public sealed class ListOrdersEndpointTests(OrderApiFactory factory) : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewCustomer() => $"lista-{Guid.NewGuid():N}"[..24];

    private async Task<PagedDto<OrderSummaryDto>> ListAsync(string query)
    {
        var response = await _client.GetAsync($"/api/orders?{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadAsAsync<PagedDto<OrderSummaryDto>>();
    }

    [Fact]
    public async Task Get_WithoutFilters_ReturnsFirstPageNewestFirst()
    {
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));
        for (var i = 0; i < 3; i++)
        {
            factory.Clock.Advance(TimeSpan.FromMinutes(1));
            await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: NewCustomer()));
        }

        var page = await ListAsync(string.Empty);

        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
        Assert.True(page.TotalItems >= 3);
        Assert.Equal(page.Items.OrderByDescending(i => i.CreatedAt).Select(i => i.Id), page.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task Get_FilterByCustomer_ReturnsOnlyThatCustomer()
    {
        var customer = NewCustomer();
        var mine = await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: customer));
        await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: NewCustomer()));

        var page = await ListAsync($"customerId={customer}");

        var summary = Assert.Single(page.Items);
        Assert.Equal(mine.Id, summary.Id);
        Assert.Equal(60.50m, summary.Total);
        Assert.Equal(2, summary.ItemCount);
        Assert.Equal("Created", summary.Status);
        Assert.Equal("Web", summary.SalesChannel);
        Assert.Equal(1, page.TotalItems);
        Assert.Equal(1, page.TotalPages);
    }

    [Fact]
    public async Task Get_CombinedFilters_ReturnOnlyOrdersMatchingAll()
    {
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));
        var customer = NewCustomer();
        await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: customer, salesChannel: "Web"));
        await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: customer, salesChannel: "App"));
        var shippedWeb = await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: customer, salesChannel: "Web"));
        foreach (var status in new[] { "PaymentApproved", "Picking", "Shipped" })
        {
            await _client.PostJsonAsync($"/api/orders/{shippedWeb.Id}/status-transitions", new { targetStatus = status, responsible = "op" });
        }

        var page = await ListAsync($"customerId={customer}&status=Shipped&salesChannel=Web&from=2026-12-01&to=2026-12-01");

        Assert.Equal(shippedWeb.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task Get_DateFilter_UsesBrasiliaDay()
    {
        // 22:00 on 31/01 in Brasília is already 01/02 in UTC.
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 2, 1, 1, 0, 0, TimeSpan.Zero));
        var customer = NewCustomer();
        var order = await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: customer));

        var onJanuary31 = await ListAsync($"customerId={customer}&from=2026-01-31&to=2026-01-31");
        var onFebruary1 = await ListAsync($"customerId={customer}&from=2026-02-01&to=2026-02-01");
        var fromJanuary31 = await ListAsync($"customerId={customer}&from=2026-01-31");
        var untilJanuary30 = await ListAsync($"customerId={customer}&to=2026-01-30");

        Assert.Equal(order.Id, Assert.Single(onJanuary31.Items).Id);
        Assert.Empty(onFebruary1.Items);
        Assert.Single(fromJanuary31.Items);
        Assert.Empty(untilJanuary30.Items);
    }

    [Fact]
    public async Task Get_PageBeyondLast_ReturnsEmptyWithMetadata()
    {
        var customer = NewCustomer();
        for (var i = 0; i < 3; i++)
        {
            await _client.CreateOrderAsync(OrderRequests.ValidOrder(customerId: customer));
        }

        var page = await ListAsync($"customerId={customer}&page=5&pageSize=2");

        Assert.Empty(page.Items);
        Assert.Equal(3, page.TotalItems);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(5, page.Page);
        Assert.Equal(2, page.PageSize);
    }

    [Fact]
    public async Task Get_NoMatches_ReturnsZeroTotal()
    {
        var page = await ListAsync($"customerId={NewCustomer()}");

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalItems);
    }

    [Fact]
    public async Task Get_SeveralInvalidParameters_ReportsAllAtOnce()
    {
        var response = await _client.GetAsync("/api/orders?page=0&pageSize=500&from=2026-12-10&to=2026-12-01&status=Foo");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal(["from", "page", "pageSize", "status"], problem.Errors!.Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=500", "pageSize")]
    [InlineData("from=2026-12-10&to=2026-12-01", "from")]
    [InlineData("status=Foo", "status")]
    [InlineData("salesChannel=Fax", "salesChannel")]
    [InlineData("from=2026-13-01", "from")]
    public async Task Get_InvalidParameters_Returns400(string query, string field)
    {
        var response = await _client.GetAsync($"/api/orders?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.True(problem.HasErrorFor(field), $"Esperava erro em '{field}', recebido: {string.Join(", ", problem.Errors?.Keys.ToArray() ?? [])}");
    }
}
