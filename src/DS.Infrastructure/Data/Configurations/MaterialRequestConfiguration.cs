using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class MaterialRequestConfiguration : IEntityTypeConfiguration<MaterialRequest>
{
    public void Configure(EntityTypeBuilder<MaterialRequest> builder)
    {
        builder.ToTable("material_request", table =>
        {
            table.HasCheckConstraint("ck_material_request_title", "length(btrim(title)) > 0");
            table.HasCheckConstraint("ck_material_request_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_material_request_suggested_price", "suggested_price_dkk >= 0");
            table.HasCheckConstraint("ck_material_request_status", "status IN (1, 2, 3, 4)");
            table.HasCheckConstraint("ck_material_request_source", "source IN (1, 2, 3)");
            table.HasCheckConstraint("ck_material_request_line_status", "line_status IN (1, 2, 3)");
            table.HasCheckConstraint("ck_material_request_rejected", "status <> 4 OR length(btrim(coalesce(rejection_reason, ''))) > 0");
            table.HasCheckConstraint("ck_material_request_question", "status <> 2 OR length(btrim(coalesce(question, ''))) > 0");
            table.HasCheckConstraint("ck_material_request_approved", "status <> 3 OR (material_id IS NOT NULL AND source IS NOT NULL AND line_status IS NOT NULL)");
            table.HasCheckConstraint("ck_material_request_line_status_approved", "line_status IS NULL OR status = 3");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityAlwaysColumn();

        builder.HasOne(x => x.Activity)
            .WithMany()
            .HasForeignKey(x => x.ActivityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Material)
            .WithMany(x => x.Requests)
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FinanceEntry>()
            .WithMany()
            .HasForeignKey(x => x.FinanceEntryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.FinanceEntryId);

        builder.HasIndex(x => x.Status);

        builder.Property(x => x.Title)
            .IsRequired();

        builder.Property(x => x.SuggestedPriceDkk)
            .HasPrecision(10, 2);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValueSql("1");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.CreatedByUserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.ReviewedByUserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.QuestionAskedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.QuestionAskedByUserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.AnsweredByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.AnsweredByUserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.StatusChangedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(x => x.StatusChangedByUserId);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");
    }
}
