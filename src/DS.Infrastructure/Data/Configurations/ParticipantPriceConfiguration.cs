using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class ParticipantPriceConfiguration : IEntityTypeConfiguration<ParticipantPrice>
{
    public void Configure(EntityTypeBuilder<ParticipantPrice> builder)
    {
        builder.ToTable("participant_price", table =>
        {
            table.HasCheckConstraint("ck_participant_price_kind", "kind IN ('FullWeek', 'HalfWeek', 'Day')");
            table.HasCheckConstraint("ck_participant_price_amount", "amount_dkk >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.Kind)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.HasIndex(x => x.Kind)
            .IsUnique();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
