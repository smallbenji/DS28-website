using DS.Application.Data;
using DS.Application.Services.Groups;
using DS.Domain.DTOs;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Registration
{
    public class RegistrationSettingsService(IDataDbContext dataDb)
    {
        public async Task<RegistrationSettingsDto> GetSettings()
        {
            return await dataDb.RegistrationSettings
                .AsNoTracking()
                .Where(s => s.Id == GroupLookup.RegistrationSettingsId)
                .Select(s => new RegistrationSettingsDto
                {
                    IsPreSignupOpen = s.IsPreSignupOpen,
                    IsSignupOpen = s.IsSignupOpen,
                    IsActivityWishRoundOpen = s.IsActivityWishRoundOpen,
                    IsActivitySignupOpen = s.IsActivitySignupOpen
                })
                .SingleOrDefaultAsync();
        }

        public async Task<RegistrationSettingsDto> UpdateSettings(RegistrationSettingsDto data)
        {
            var settings = await dataDb.RegistrationSettings
                .SingleOrDefaultAsync(s => s.Id == GroupLookup.RegistrationSettingsId);
            if (settings == null) return null;

            if (data.IsPreSignupOpen != null) settings.IsPreSignupOpen = data.IsPreSignupOpen.Value;
            if (data.IsSignupOpen != null) settings.IsSignupOpen = data.IsSignupOpen.Value;
            if (data.IsActivityWishRoundOpen != null) settings.IsActivityWishRoundOpen = data.IsActivityWishRoundOpen.Value;
            if (data.IsActivitySignupOpen != null) settings.IsActivitySignupOpen = data.IsActivitySignupOpen.Value;

            await dataDb.SaveChangesAsync();

            return new RegistrationSettingsDto
            {
                IsPreSignupOpen = settings.IsPreSignupOpen,
                IsSignupOpen = settings.IsSignupOpen,
                IsActivityWishRoundOpen = settings.IsActivityWishRoundOpen,
                IsActivitySignupOpen = settings.IsActivitySignupOpen
            };
        }

        public async Task<RegistrationDatesDto> GetDates()
        {
            return await dataDb.RegistrationSettings
                .AsNoTracking()
                .Where(settings => settings.Id == GroupLookup.RegistrationSettingsId)
                .Select(settings => new RegistrationDatesDto
                {
                    PreSignupOpensOn = settings.PreSignupOpensOn,
                    PreSignupClosesOn = settings.PreSignupClosesOn,
                    SignupOpensOn = settings.SignupOpensOn,
                    SignupClosesOn = settings.SignupClosesOn,
                    ActivityWishRoundOpensOn = settings.ActivityWishRoundOpensOn,
                    ActivityWishRoundClosesOn = settings.ActivityWishRoundClosesOn,
                    ActivitySignupOpensOn = settings.ActivitySignupOpensOn,
                    ActivitySignupClosesOn = settings.ActivitySignupClosesOn,
                    PaymentDueOn = settings.PaymentDueOn
                })
                .SingleOrDefaultAsync();
        }

        public async Task<ServiceResult<RegistrationDatesDto>> UpdateDates(RegistrationDatesDto data)
        {
            if (data == null) return new ServiceResult(ServiceOutcome.Invalid, "Angiv tilmeldingens datoer.");

            var closesBeforeOpening = data.PreSignupClosesOn < data.PreSignupOpensOn
                || data.SignupClosesOn < data.SignupOpensOn
                || data.ActivityWishRoundClosesOn < data.ActivityWishRoundOpensOn
                || data.ActivitySignupClosesOn < data.ActivitySignupOpensOn;
            if (closesBeforeOpening) return new ServiceResult(ServiceOutcome.Invalid, "En tilmelding kan ikke lukke, før den åbner.");

            var settings = await dataDb.RegistrationSettings
                .SingleOrDefaultAsync(candidate => candidate.Id == GroupLookup.RegistrationSettingsId);
            if (settings == null) return new ServiceResult(ServiceOutcome.NotFound, "Tilmeldingsindstillingerne kunne ikke findes.");

            settings.PreSignupOpensOn = data.PreSignupOpensOn;
            settings.PreSignupClosesOn = data.PreSignupClosesOn;
            settings.SignupOpensOn = data.SignupOpensOn;
            settings.SignupClosesOn = data.SignupClosesOn;
            settings.ActivityWishRoundOpensOn = data.ActivityWishRoundOpensOn;
            settings.ActivityWishRoundClosesOn = data.ActivityWishRoundClosesOn;
            settings.ActivitySignupOpensOn = data.ActivitySignupOpensOn;
            settings.ActivitySignupClosesOn = data.ActivitySignupClosesOn;
            settings.PaymentDueOn = data.PaymentDueOn;

            await dataDb.SaveChangesAsync();

            return new ServiceResult<RegistrationDatesDto>(ServiceOutcome.Success, data);
        }
    }
}
