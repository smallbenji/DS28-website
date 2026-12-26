using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class SiteProgramDayConfiguration : IEntityTypeConfiguration<SiteProgramDay>
{
    public void Configure(EntityTypeBuilder<SiteProgramDay> builder)
    {
        builder.ToTable("site_program_day");

        builder.HasKey(x => x.CampDayId);

        builder.Property(x => x.CampDayId)
            .ValueGeneratedNever();

        builder.Property(x => x.Title)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.IsPublished)
            .IsRequired();

        builder.HasOne(x => x.CampDay)
            .WithOne()
            .HasForeignKey<SiteProgramDay>(x => x.CampDayId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.CampDayId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
