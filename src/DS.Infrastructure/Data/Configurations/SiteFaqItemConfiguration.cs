using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class SiteFaqItemConfiguration : IEntityTypeConfiguration<SiteFaqItem>
{
    public void Configure(EntityTypeBuilder<SiteFaqItem> builder)
    {
        builder.ToTable("site_faq_item");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.Question)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(x => x.AnswerHtml)
            .IsRequired()
            .HasDefaultValue("");

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.IsPublished)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasIndex(x => x.SortOrder)
            .HasDatabaseName("ix_site_faq_item_sort_order");

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
