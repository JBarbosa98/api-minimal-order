namespace OrderManagement.IntegrationTests.Infrastructure;

/// <summary>Request bodies for the orders API. Anonymous objects keep each test's payload explicit.</summary>
public static class OrderRequests
{
    public const string OrdersUrl = "/api/orders";

    /// <summary>The example from the spec: 2 × R$ 10,00 + 1 × R$ 25,50 to SP (R$ 15,00 shipping) = R$ 60,50.</summary>
    public static Dictionary<string, object?> ValidOrder(
        string customerId = "cli-123",
        string salesChannel = "Web",
        string? couponCode = null,
        decimal? expectedTotal = null,
        object[]? items = null,
        string state = "SP")
    {
        var body = new Dictionary<string, object?>
        {
            ["customerId"] = customerId,
            ["salesChannel"] = salesChannel,
            ["paymentMethod"] = "Pix",
            ["items"] = items ?? new object[]
            {
                new { sku = "SKU-A", quantity = 2, unitPrice = 10.00m },
                new { sku = "SKU-B", quantity = 1, unitPrice = 25.50m }
            },
            ["shippingAddress"] = new
            {
                street = "Rua das Flores",
                number = "100",
                complement = "Apto 12",
                district = "Centro",
                city = "São Paulo",
                state,
                zipCode = "01001-000"
            }
        };
        if (couponCode is not null)
        {
            body["couponCode"] = couponCode;
        }

        if (expectedTotal is not null)
        {
            body["expectedTotal"] = expectedTotal;
        }

        return body;
    }

    public static async Task<OrderDetailsDto> CreateOrderAsync(this HttpClient client, Dictionary<string, object?>? body = null)
    {
        var response = await client.PostJsonAsync(OrdersUrl, body ?? ValidOrder());
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        return await response.ReadAsAsync<OrderDetailsDto>();
    }
}
