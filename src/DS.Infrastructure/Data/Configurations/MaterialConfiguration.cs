using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> builder)
    {
        builder.ToTable("material", table =>
        {
            table.HasCheckConstraint("ck_material_price", "price >= 0");
            table.HasCheckConstraint("ck_material_unit", "length(btrim(unit)) > 0");
            table.HasCheckConstraint("ck_material_kind", "kind IN (1, 2)");
            table.HasCheckConstraint("ck_material_fully_purchased_by", "fully_purchased_by_user_id IS NULL OR fully_purchased_at IS NOT NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.Price)
            .HasColumnType("numeric(10, 2)")
            .IsRequired()
            .HasDefaultValueSql("0");

        builder.Property(x => x.Unit)
            .IsRequired()
            .HasDefaultValueSql("'stk.'");

        builder.Property(x => x.Kind)
            .IsRequired()
            .HasDefaultValueSql("1");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.FullyPurchasedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.FullyPurchasedByUserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.BuyerUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.BuyerUserId);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
