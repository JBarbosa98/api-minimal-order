namespace OrderManagement.Domain.Orders;

/// <summary>Business names in Portuguese, used in messages shown to API clients.</summary>
public static class EnumDisplayNames
{
    public static string ToDisplayName(this OrderStatus status) => status switch
    {
        OrderStatus.Created => "Criado",
        OrderStatus.PaymentApproved => "Pagamento Aprovado",
        OrderStatus.Picking => "Em Separação",
        OrderStatus.Shipped => "Enviado",
        OrderStatus.Delivered => "Entregue",
        OrderStatus.Cancelled => "Cancelado",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
    };

    public static string ToDisplayName(this SalesChannel channel) => channel switch
    {
        SalesChannel.Web => "Web",
        SalesChannel.App => "Aplicativo",
        SalesChannel.PhysicalStore => "Loja Física",
        SalesChannel.Marketplace => "Marketplace",
        SalesChannel.Telesales => "Televendas",
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, null)
    };

    public static string ToDisplayName(this PaymentMethod method) => method switch
    {
        PaymentMethod.CreditCard => "Cartão de Crédito",
        PaymentMethod.DebitCard => "Cartão de Débito",
        PaymentMethod.Pix => "Pix",
        PaymentMethod.BankSlip => "Boleto",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null)
    };
}
