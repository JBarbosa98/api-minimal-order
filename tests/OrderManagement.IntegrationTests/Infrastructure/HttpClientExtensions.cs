using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrderManagement.IntegrationTests.Infrastructure;

public static class HttpClientExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body, Json);

    public static Task<HttpResponseMessage> PostRawJsonAsync(this HttpClient client, string url, string json) =>
        client.PostAsync(url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

    public static async Task<T> ReadAsAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public static async Task<ProblemResponse> ReadProblemAsync(this HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.ReadAsAsync<ProblemResponse>();
    }
}

/// <summary>ProblemDetails as seen by a client (contracts/orders-api.md).</summary>
public sealed class ProblemResponse
{
    public string? Title { get; init; }

    public int? Status { get; init; }

    public string? Detail { get; init; }

    public string? Code { get; init; }

    public Dictionary<string, string[]>? Errors { get; init; }

    public JsonElement? Pricing { get; init; }

    /// <summary>Error messages for a field, matching the exact JSON path from the contract (e.g. "items[0].quantity").</summary>
    public string[] ErrorsFor(string field) => Errors?.GetValueOrDefault(field) ?? [];

    public bool HasErrorFor(string field) => ErrorsFor(field).Length > 0;
}
