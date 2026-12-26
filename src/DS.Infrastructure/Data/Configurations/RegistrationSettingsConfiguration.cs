using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DS.Infrastructure.Data.Configurations;
public class RegistrationSettingsConfiguration : IEntityTypeConfiguration<RegistrationSettings>
{
    public void Configure(EntityTypeBuilder<RegistrationSettings> builder)
    {
        builder.ToTable("registration_settings", table =>
        {
            table.HasCheckConstraint("ck_registration_settings_id", "id = 1");
            table.HasCheckConstraint("ck_registration_settings_pre_signup_dates", "pre_signup_closes_on >= pre_signup_opens_on");
            table.HasCheckConstraint("ck_registration_settings_signup_dates", "signup_closes_on >= signup_opens_on");
            table.HasCheckConstraint("ck_registration_settings_activity_wish_round_dates", "activity_wish_round_closes_on >= activity_wish_round_opens_on");
            table.HasCheckConstraint("ck_registration_settings_activity_signup_dates", "activity_signup_closes_on >= activity_signup_opens_on");
        });

        builder.HasKey(x => x.Id);

        builder.HasData(new RegistrationSettings
        {
            Id = 1,
            IsPreSignupOpen = false
        });

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .HasDefaultValueSql("1");

        builder.Property(x => x.IsPreSignupOpen)
            .IsRequired()
            .HasDefaultValueSql("FALSE")
            .HasSentinel(false);

        builder.Property(x => x.IsSignupOpen)
            .IsRequired()
            .HasDefaultValueSql("FALSE")
            .HasSentinel(false);

        builder.Property(x => x.IsActivityWishRoundOpen)
            .IsRequired()
            .HasDefaultValueSql("FALSE")
            .HasSentinel(false);

        builder.Property(x => x.IsActivitySignupOpen)
            .IsRequired()
            .HasDefaultValueSql("FALSE")
            .HasSentinel(false);
    }
}
