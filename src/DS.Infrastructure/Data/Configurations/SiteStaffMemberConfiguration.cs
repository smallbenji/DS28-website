using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class SiteStaffMemberConfiguration : IEntityTypeConfiguration<SiteStaffMember>
{
    public void Configure(EntityTypeBuilder<SiteStaffMember> builder)
    {
        builder.ToTable("site_staff_member", table =>
        {
            table.HasCheckConstraint("ck_site_staff_member_district", "district IN ('DANEHOF', 'FIONIA')");
        });

        builder.HasKey(x => x.UserId);

        builder.HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<SiteStaffMember>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Title)
            .HasMaxLength(200);

        builder.Property(x => x.District)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
