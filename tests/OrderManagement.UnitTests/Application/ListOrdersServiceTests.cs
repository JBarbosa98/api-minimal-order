using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Orders.List;
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Orders;
using OrderManagement.UnitTests.Fakes;
using OrderManagement.UnitTests.Support;

namespace OrderManagement.UnitTests.Application;

public sealed class ListOrdersServiceTests
{
    private readonly InMemoryOrderRepository _orders = new();
    private readonly FakeTimeProvider _clock = new();

    private ListOrdersService Service() => new(_orders, new BusinessTimeZone());

    private async Task AddOrdersAsync(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _clock.Advance(TimeSpan.FromMinutes(1));
            await _orders.AddAsync(TestData.NewOrder(_clock), CancellationToken.None);
        }
    }

    [Fact]
    public async Task Execute_DateFilters_BecomeWholeBrasiliaDaysInUtc()
    {
        await Service().ExecuteAsync(
            new ListOrdersQuery(From: new DateOnly(2026, 1, 31), To: new DateOnly(2026, 1, 31)), CancellationToken.None);

        Assert.Equal(new DateTimeOffset(2026, 1, 31, 3, 0, 0, TimeSpan.Zero), _orders.LastCriteria!.CreatedFromUtc);
        Assert.Equal(new DateTimeOffset(2026, 2, 1, 3, 0, 0, TimeSpan.Zero), _orders.LastCriteria.CreatedBeforeUtc);
    }

    [Fact]
    public async Task Execute_ComputesTotalPages()
    {
        await AddOrdersAsync(45);

        var result = await Service().ExecuteAsync(new ListOrdersQuery(), CancellationToken.None);

        Assert.Equal(45, result.Value.TotalItems);
        Assert.Equal(3, result.Value.TotalPages);
        Assert.Equal(ListOrdersQuery.DefaultPageSize, result.Value.Items.Count);
        Assert.Equal(1, result.Value.Page);
        Assert.Equal(20, result.Value.PageSize);
    }

    [Fact]
    public async Task Execute_PageBeyondLast_ReturnsEmptyWithMetadata()
    {
        await AddOrdersAsync(3);

        var result = await Service().ExecuteAsync(new ListOrdersQuery(Page: 5, PageSize: 2), CancellationToken.None);

        Assert.Empty(result.Value.Items);
        Assert.Equal(3, result.Value.TotalItems);
        Assert.Equal(2, result.Value.TotalPages);
        Assert.Equal(5, result.Value.Page);
    }

    [Fact]
    public async Task Execute_NoMatches_ReturnsZeroTotal()
    {
        var result = await Service().ExecuteAsync(new ListOrdersQuery(CustomerId: "ninguem"), CancellationToken.None);

        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.TotalItems);
        Assert.Equal(0, result.Value.TotalPages);
    }

    [Fact]
    public async Task Execute_OrdersNewestFirst()
    {
        await AddOrdersAsync(3);

        var result = await Service().ExecuteAsync(new ListOrdersQuery(), CancellationToken.None);

        Assert.Equal(result.Value.Items.OrderByDescending(i => i.CreatedAt), result.Value.Items);
    }

    [Theory]
    [InlineData(0, 20, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    public async Task Execute_InvalidPaging_FailsWithValidation(int page, int pageSize, string field)
    {
        var result = await Service().ExecuteAsync(new ListOrdersQuery(Page: page, PageSize: pageSize), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(field, result.Error.Field);
    }

    [Fact]
    public async Task Execute_FromAfterTo_FailsWithValidation()
    {
        var result = await Service().ExecuteAsync(
            new ListOrdersQuery(From: new DateOnly(2026, 12, 10), To: new DateOnly(2026, 12, 1)), CancellationToken.None);

        Assert.Equal("from", result.Error.Field);
    }

    [Fact]
    public async Task Execute_FiltersByStatusAndChannel()
    {
        var web = TestData.NewOrder(_clock, SalesChannel.Web);
        var app = TestData.NewOrder(_clock, SalesChannel.App);
        web.AdvanceTo(OrderStatus.PaymentApproved, TestData.Responsible(), null, _clock);
        await _orders.AddAsync(web, CancellationToken.None);
        await _orders.AddAsync(app, CancellationToken.None);

        var result = await Service().ExecuteAsync(
            new ListOrdersQuery(Status: OrderStatus.PaymentApproved, SalesChannel: SalesChannel.Web), CancellationToken.None);

        Assert.Equal(web.Id, Assert.Single(result.Value.Items).Id);
    }
}
