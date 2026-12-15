using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupplyGrid360.Domain.Entities;

namespace SupplyGrid360.Infrastructure.Persistence.Configurations;

public sealed class ReorderAlertConfiguration : IEntityTypeConfiguration<ReorderAlert>
{
    public void Configure(EntityTypeBuilder<ReorderAlert> builder)
    {
        builder.ToTable("ReorderAlerts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.CurrentAvailableStock)
            .IsRequired();

        builder.Property(a => a.Threshold)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(a => a.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(a => new { a.WarehouseId, a.ProductId, a.Status });

        builder.HasOne(a => a.Warehouse)
            .WithMany(w => w.ReorderAlerts)
            .HasForeignKey(a => a.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Product)
            .WithMany(p => p.ReorderAlerts)
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
