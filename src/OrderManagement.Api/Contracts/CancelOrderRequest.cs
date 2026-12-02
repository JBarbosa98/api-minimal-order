using System.ComponentModel.DataAnnotations;
using OrderManagement.Api.Validation;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Api.Contracts;

public sealed class CancelOrderRequest
{
    [Required(ErrorMessage = "O motivo do cancelamento é obrigatório.")]
    [MaxLength(OrderStatusHistoryEntry.NoteMaxLength, ErrorMessage = "O motivo do cancelamento deve ter no máximo 500 caracteres.")]
    public string? Reason { get; init; }

    [Required(ErrorMessage = "O responsável é obrigatório.")]
    [Responsible]
    public string? Responsible { get; init; }
}
