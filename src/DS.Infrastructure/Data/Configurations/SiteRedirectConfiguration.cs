using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class SiteRedirectConfiguration : IEntityTypeConfiguration<SiteRedirect>
{
    public void Configure(EntityTypeBuilder<SiteRedirect> builder)
    {
        builder.ToTable("site_redirect");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.FromPath)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(x => x.FromPath)
            .IsUnique();

        builder.Property(x => x.ToPath)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
