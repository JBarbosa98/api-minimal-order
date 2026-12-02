using OrderManagement.Api.ErrorHandling;

namespace OrderManagement.Api.Endpoints;

/// <summary>Reads the order id from the route; a malformed id is an input error (400), not "not found" (R-20).</summary>
internal static class RouteIdParser
{
    private const string Field = "id";
    private const string InvalidIdMessage = "O identificador do pedido é inválido.";

    public static bool TryParse(string id, out Guid orderId, out IResult problem)
    {
        if (Guid.TryParse(id, out orderId))
        {
            problem = TypedResults.Ok();
            return true;
        }

        problem = TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [Field] = [InvalidIdMessage] },
            title: ErrorMessages.ValidationTitle);
        return false;
    }
}
