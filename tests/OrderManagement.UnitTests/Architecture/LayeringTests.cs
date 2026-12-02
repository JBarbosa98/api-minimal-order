using System.Reflection;
using OrderManagement.Application.Orders.Create;
using OrderManagement.Domain.Orders;

namespace OrderManagement.UnitTests.Architecture;

/// <summary>Constitution principles I–III: the inner layers must not depend on EF Core, ASP.NET Core or outer layers.</summary>
public sealed class LayeringTests
{
    private static readonly Assembly Domain = typeof(Order).Assembly;
    private static readonly Assembly Application = typeof(CreateOrderService).Assembly;

    private static string[] ReferencedNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

    [Fact]
    public void Domain_DoesNotReferenceOtherProjectsOrFrameworks()
    {
        var references = ReferencedNames(Domain);

        Assert.DoesNotContain(references, r => r.StartsWith("OrderManagement.", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.Extensions", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_DoesNotReferenceEfCoreAspNetCoreOrOuterLayers()
    {
        var references = ReferencedNames(Application);

        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain("OrderManagement.Infrastructure", references);
        Assert.DoesNotContain("OrderManagement.Api", references);
        Assert.Contains("OrderManagement.Domain", references);
    }
}
