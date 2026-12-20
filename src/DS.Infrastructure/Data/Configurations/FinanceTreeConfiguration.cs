using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations
{
    public class FinanceCategoryConfiguration : IEntityTypeConfiguration<FinanceCategory>
    {
        public void Configure(EntityTypeBuilder<FinanceCategory> builder)
        {
            builder.ToTable("finance_category");
            builder.HasAlternateKey(x => new { x.Id, x.Kind });
            builder.HasOne<FinanceCategory>()
                .WithMany()
                .HasForeignKey(x => new { x.ParentId, x.Kind })
                .HasPrincipalKey(x => new { x.Id, x.Kind })
                .OnDelete(DeleteBehavior.Restrict);
            builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
            builder.Property(x => x.Version).IsConcurrencyToken();
        }
    }

    public class FinanceEntryConfiguration : IEntityTypeConfiguration<FinanceEntry>
    {
        public void Configure(EntityTypeBuilder<FinanceEntry> builder)
        {
            builder.ToTable("finance_entry", table =>
            {
                table.HasCheckConstraint("ck_finance_entry_participant_payment_actual", "NOT is_participant_payment OR actual_dkk IS NULL");
            });
            builder.HasOne<FinanceCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Activity>().WithMany().HasForeignKey(x => x.ActivityId).OnDelete(DeleteBehavior.SetNull);
            builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
            builder.Property(x => x.BudgetDkk).HasPrecision(14, 2);
            builder.Property(x => x.ActualDkk).HasPrecision(14, 2);
            builder.Property(x => x.IsParticipantPayment)
                .IsRequired()
                .HasDefaultValueSql("FALSE")
                .HasSentinel(false);
            builder.HasIndex(x => x.IsParticipantPayment)
                .IsUnique()
                .HasFilter("is_participant_payment")
                .HasDatabaseName("uq_finance_entry_participant_payment");
            builder.Property(x => x.Version).IsConcurrencyToken();
        }
    }
}
