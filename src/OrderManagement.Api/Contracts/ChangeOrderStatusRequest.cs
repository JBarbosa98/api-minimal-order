using System.ComponentModel.DataAnnotations;
using OrderManagement.Api.Validation;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Contracts;

public sealed class ChangeOrderStatusRequest
{
    [Required(ErrorMessage = "O status de destino é obrigatório.")]
    [EnumValue(typeof(OrderStatus))]
    public string? TargetStatus { get; init; }

    [Required(ErrorMessage = "O responsável é obrigatório.")]
    [Responsible]
    public string? Responsible { get; init; }

    [MaxLength(OrderStatusHistoryEntry.NoteMaxLength, ErrorMessage = "A observação deve ter no máximo 500 caracteres.")]
    public string? Note { get; init; }
}
