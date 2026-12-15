using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupplyGrid360.Domain.Entities;

namespace SupplyGrid360.Infrastructure.Persistence.Configurations;

public sealed class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> builder)
    {
        builder.ToTable("PurchaseOrderLines");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.QuantityOrdered)
            .IsRequired();

        builder.Property(l => l.UnitCost)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.HasIndex(l => new { l.PurchaseOrderId, l.ProductId })
            .IsUnique();

        builder.HasOne(l => l.PurchaseOrder)
            .WithMany(po => po.Lines)
            .HasForeignKey(l => l.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(l => l.Product)
            .WithMany(p => p.PurchaseOrderLines)
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
