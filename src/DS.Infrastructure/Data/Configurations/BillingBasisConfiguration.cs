using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations
{
    public class BillingBasisConfiguration : IEntityTypeConfiguration<BillingBasis>
    {
        public void Configure(EntityTypeBuilder<BillingBasis> builder)
        {
            builder.ToTable("billing_basis");
            builder.Property(x => x.Id).UseIdentityAlwaysColumn();
            builder.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
            builder.HasIndex(x => new { x.GroupId, x.Id }).HasDatabaseName("idx_billing_basis_group_id");
            builder.HasIndex(x => x.CreatedByUserId);
        }
    }
}
