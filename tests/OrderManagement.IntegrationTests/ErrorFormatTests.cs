using System.Net;
using OrderManagement.IntegrationTests.Infrastructure;

namespace OrderManagement.IntegrationTests;

/// <summary>Constitution principle V: every error is application/problem+json in Portuguese, also in Production.</summary>
public sealed class ErrorFormatTests(ProductionOrderApiFactory factory) : IClassFixture<ProductionOrderApiFactory>
{
    private static readonly string[] PortugueseTitles =
    [
        "Um ou mais campos são inválidos.",
        "O corpo da requisição é inválido ou está mal formatado.",
        "Um ou mais parâmetros da requisição são inválidos.",
        "Recurso não encontrado.",
        "Não foi possível registrar o pedido.",
        "Não foi possível alterar o status do pedido.",
        "Não foi possível cancelar o pedido."
    ];

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task MalformedJson_InProduction_Returns400ProblemDetails()
    {
        var response = await _client.PostRawJsonAsync(OrderRequests.OrdersUrl, "{ nope");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("O corpo da requisição é inválido ou está mal formatado.", (await response.ReadProblemAsync()).Title);
    }

    [Fact]
    public async Task UnknownStatusInQuery_InProduction_Returns400ForTheField()
    {
        var response = await _client.GetAsync("/api/orders?status=Foo");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadProblemAsync()).HasErrorFor("status"));
    }

    [Fact]
    public async Task NonNumericPage_InProduction_Returns400ProblemDetails()
    {
        var response = await _client.GetAsync("/api/orders?page=abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Um ou mais parâmetros da requisição são inválidos.", (await response.ReadProblemAsync()).Title);
    }

    [Fact]
    public async Task AllErrorKinds_UseProblemJsonWithPortugueseTitles()
    {
        var order = await _client.CreateOrderAsync();
        var responses = new[]
        {
            await _client.PostJsonAsync(OrderRequests.OrdersUrl, new { }),
            await _client.GetAsync("/api/orders/abc"),
            await _client.GetAsync($"/api/orders/{Guid.NewGuid()}"),
            await _client.PostJsonAsync(OrderRequests.OrdersUrl, OrderRequests.ValidOrder(expectedTotal: 1.00m)),
            await _client.PostJsonAsync($"/api/orders/{order.Id}/status-transitions", new { targetStatus = "Delivered", responsible = "op" }),
            await _client.PostJsonAsync($"/api/orders/{Guid.NewGuid()}/cancellation", new { reason = "x", responsible = "op" })
        };

        Assert.Equal(
            [HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, HttpStatusCode.NotFound,
             HttpStatusCode.UnprocessableEntity, HttpStatusCode.UnprocessableEntity, HttpStatusCode.NotFound],
            responses.Select(r => r.StatusCode));
        foreach (var response in responses)
        {
            var problem = await response.ReadProblemAsync();
            Assert.Contains(problem.Title, PortugueseTitles);
        }
    }
}
