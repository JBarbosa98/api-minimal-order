using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderManagement.Domain.Orders;

namespace OrderManagement.Infrastructure.Persistence.Configurations;

internal sealed class OrderStatusHistoryEntryConfiguration : IEntityTypeConfiguration<OrderStatusHistoryEntry>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistoryEntry> builder)
    {
        builder.ToTable("OrderStatusHistory");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Responsible).IsRequired();
        builder.Property(e => e.Note).HasMaxLength(OrderStatusHistoryEntry.NoteMaxLength);
    }
}
