using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

/// <summary>Uses the coupons seeded by the migrations (data-model.md); the clock is fixed on 2026-12-01.</summary>
public sealed class CreateOrderWithCouponEndpointTests(OrderApiFactory factory) : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_PercentageCouponWithSpacesAndLowercase_AppliesDiscount()
    {
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));

        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(couponCode: " bemvindo10 "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.ReadAsAsync<OrderDetailsDto>();
        Assert.Equal(new PricingDto(45.50m, 4.55m, 15.00m, 55.95m), order.Pricing);
        Assert.Equal("BEMVINDO10", order.AppliedCoupon?.Code);
        Assert.Equal("Percentage", order.AppliedCoupon?.Type);
        Assert.Equal(10m, order.AppliedCoupon?.Value);
    }

    [Theory]
    [InlineData("EXPIRADO", "coupon.expired")]
    [InlineData("INATIVO", "coupon.inactive")]
    [InlineData("DESCONTO20", "coupon.minimum_not_reached")]
    [InlineData("NAOEXISTE", "coupon.not_found")]
    public async Task Post_InvalidCoupon_Returns422WithSpecificCode(string couponCode, string expectedCode)
    {
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));
        var customerId = $"cupom-{Guid.NewGuid():N}"[..24];

        var response = await _client.PostJsonAsync(
            OrderRequests.OrdersUrl, OrderRequests.ValidOrder(customerId: customerId, couponCode: couponCode));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal(expectedCode, problem.Code);
        Assert.Contains(couponCode, problem.Detail);
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection(factory.ConnectionString);
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Orders WHERE CustomerId = $id";
        command.Parameters.AddWithValue("$id", customerId);
        Assert.Equal(0L, (long)(await command.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task Post_FixedCouponAboveMinimum_AppliesFixedDiscount()
    {
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero));
        var body = OrderRequests.ValidOrder(couponCode: "DESCONTO20", items: [new { sku = "SKU-A", quantity = 4, unitPrice = 30.00m }]);

        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.ReadAsAsync<OrderDetailsDto>();
        Assert.Equal(new PricingDto(120.00m, 20.00m, 15.00m, 115.00m), order.Pricing);
    }

    [Fact]
    public async Task Post_MalformedCouponCode_Returns400()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(couponCode: "cupom!"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("couponCode"));
    }
}
