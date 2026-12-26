using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class SiteProgramItemConfiguration : IEntityTypeConfiguration<SiteProgramItem>
{
    public void Configure(EntityTypeBuilder<SiteProgramItem> builder)
    {
        builder.ToTable("site_program_item");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.StartTime)
            .IsRequired();

        builder.Property(x => x.Title)
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Icon)
            .HasMaxLength(40);

        builder.Property(x => x.IsLeadersOnly)
            .IsRequired();

        builder.HasIndex(x => x.CampDayId)
            .HasDatabaseName("ix_site_program_item_camp_day_id");
    }
}
