using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

public sealed class CreateOrderEndpointTests(OrderApiFactory factory) : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Post_ValidOrder_Returns201WithCalculatedValues()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.ReadAsAsync<OrderDetailsDto>();
        Assert.Equal($"/api/orders/{order.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Created", order.Status);
        Assert.Equal("cli-123", order.CustomerId);
        Assert.Equal(new PricingDto(45.50m, 0.00m, 15.00m, 60.50m), order.Pricing);
        Assert.Equal(20.00m, order.Items.Single(i => i.Sku == "SKU-A").Subtotal);
        Assert.Equal("01001000", order.ShippingAddress.ZipCode);
        Assert.Null(order.AppliedCoupon);
        var entry = Assert.Single(order.StatusHistory);
        Assert.Null(entry.PreviousStatus);
        Assert.Equal("Created", entry.NewStatus);
        Assert.Equal("Web", entry.Responsible);
        Assert.Equal(TimeSpan.FromHours(-3), order.CreatedAt.Offset);
    }

    [Fact]
    public async Task Post_ValuesAreSerializedWithTwoDecimalPlaces()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder());
        var json = await response.Content.ReadAsStringAsync();

        Assert.Contains("\"total\":60.50", json);
        Assert.Contains("\"shippingCost\":15.00", json);
    }

    [Fact]
    public async Task Post_SeveralInvalidFields_Returns400ListingAllErrorsInPortuguese()
    {
        var body = OrderRequests.ValidOrder(items: [new { sku = "SKU-A", quantity = 0, unitPrice = 10.00m }]);
        body.Remove("customerId");
        body["shippingAddress"] = new
        {
            street = "Rua das Flores", number = "100", district = "Centro", city = "São Paulo", state = "SP", zipCode = "123"
        };

        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("Um ou mais campos são inválidos.", problem.Title);
        Assert.Contains("O identificador do cliente é obrigatório.", problem.ErrorsFor("customerId"));
        Assert.Contains("A quantidade deve ser maior que zero.", problem.ErrorsFor("items[0].quantity"));
        Assert.Contains("O CEP deve conter 8 dígitos.", problem.ErrorsFor("shippingAddress.zipCode"));
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400ProblemDetails()
    {
        var response = await _client.PostRawJsonAsync(OrderRequests.OrdersUrl, "{ \"customerId\": ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("O corpo da requisição é inválido ou está mal formatado.", problem.Title);
    }

    [Fact]
    public async Task Post_EmptyBody_Returns400ProblemDetails()
    {
        var response = await _client.PostRawJsonAsync(OrderRequests.OrdersUrl, string.Empty);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("O corpo da requisição é inválido ou está mal formatado.", (await response.ReadProblemAsync()).Title);
    }

    [Fact]
    public async Task Post_UnknownSalesChannel_Returns400ForThatField()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(salesChannel: "Fax"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("salesChannel"));
    }

    [Fact]
    public async Task Post_DuplicateSku_Returns400()
    {
        var body = OrderRequests.ValidOrder(items:
        [
            new { sku = "SKU-A", quantity = 1, unitPrice = 10.00m },
            new { sku = "sku-a", quantity = 2, unitPrice = 10.00m }
        ]);

        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Contains(problem.ErrorsFor("items"), m => m.Contains("SKU-A", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Post_UnitPriceWithThreeDecimals_Returns400()
    {
        var body = OrderRequests.ValidOrder(items: [new { sku = "SKU-A", quantity = 1, unitPrice = 10.123m }]);

        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("items[0].unitPrice"));
    }

    [Fact]
    public async Task Post_EmptyItems_Returns400()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(items: []));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("O pedido precisa ter ao menos um item.", (await response.ReadProblemAsync()).ErrorsFor("items"));
    }

    [Fact]
    public async Task Post_ExpectedTotalMismatch_Returns422AndSavesNothing()
    {
        var customerId = $"cli-{Guid.NewGuid():N}"[..20];
        var response = await _client.PostJsonAsync(
            OrderRequests.OrdersUrl, OrderRequests.ValidOrder(customerId: customerId, expectedTotal: 50.00m));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("order.total_mismatch", problem.Code);
        Assert.Equal("O valor final informado (R$ 50,00) difere do calculado (R$ 60,50).", problem.Detail);
        Assert.Equal(60.50m, problem.Pricing!.Value.GetProperty("total").GetDecimal());
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection(factory.ConnectionString);
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Orders WHERE CustomerId = $id";
        command.Parameters.AddWithValue("$id", customerId);
        Assert.Equal(0L, (long)(await command.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task Post_ExpectedTotalMatches_Returns201()
    {
        var response = await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(expectedTotal: 60.50m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
