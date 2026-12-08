using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class SiteStaffAreaConfiguration : IEntityTypeConfiguration<SiteStaffArea>
{
    public void Configure(EntityTypeBuilder<SiteStaffArea> builder)
    {
        builder.ToTable("site_staff_area", table =>
        {
            table.HasCheckConstraint("ck_site_staff_area_open_spots", "open_spots IS NULL OR open_spots > 0");
        });

        builder.HasKey(x => x.PositionId);

        builder.Property(x => x.PositionId)
            .ValueGeneratedNever();

        builder.HasOne(x => x.Position)
            .WithOne()
            .HasForeignKey<SiteStaffArea>(x => x.PositionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.PublicName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.HasOne(x => x.LogoFile)
            .WithMany()
            .HasForeignKey(x => x.LogoFileId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
