namespace OrderManagement.Domain.ValueObjects;

/// <summary>The 27 Brazilian federative units (UF).</summary>
public static class BrazilianState
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
    };

    public static string Normalize(string? state) => (state ?? string.Empty).Trim().ToUpperInvariant();

    public static bool IsValid(string? state) => All.Contains(Normalize(state));
}
