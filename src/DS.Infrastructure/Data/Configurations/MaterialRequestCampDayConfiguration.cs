using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class MaterialRequestCampDayConfiguration : IEntityTypeConfiguration<MaterialRequestCampDay>
{
    public void Configure(EntityTypeBuilder<MaterialRequestCampDay> builder)
    {
        builder.ToTable("material_request_camp_day");

        builder.HasKey(x => new { x.MaterialRequestId, x.CampDayId });

        builder.HasIndex(x => x.CampDayId)
            .HasDatabaseName("ix_material_request_camp_day_camp_day_id");

        builder.HasOne(x => x.MaterialRequest)
            .WithMany(x => x.CampDays)
            .HasForeignKey(x => x.MaterialRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CampDay)
            .WithMany()
            .HasForeignKey(x => x.CampDayId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
