using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class MaterialPurchaseConfiguration : IEntityTypeConfiguration<MaterialPurchase>
{
    public void Configure(EntityTypeBuilder<MaterialPurchase> builder)
    {
        builder.ToTable("material_purchase", table =>
        {
            table.HasCheckConstraint("ck_material_purchase_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_material_purchase_total_price", "total_price_dkk >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.HasOne(x => x.Material)
            .WithMany(x => x.Purchases)
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.PurchasedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.PurchasedByUserId);

        builder.Property(x => x.TotalPriceDkk)
            .HasPrecision(12, 2);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
