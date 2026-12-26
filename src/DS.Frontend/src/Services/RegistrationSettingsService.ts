import { apiGet, apiPut } from '@/lib/api';

export interface RegistrationSettings {
    isPreSignupOpen: boolean;
    isSignupOpen: boolean;
    isActivityWishRoundOpen: boolean;
    isActivitySignupOpen: boolean;
}

export interface RegistrationDates {
    preSignupOpensOn: string | null;
    preSignupClosesOn: string | null;
    signupOpensOn: string | null;
    signupClosesOn: string | null;
    activityWishRoundOpensOn: string | null;
    activityWishRoundClosesOn: string | null;
    activitySignupOpensOn: string | null;
    activitySignupClosesOn: string | null;
    paymentDueOn: string | null;
}

export default class RegistrationSettingsService {
    async get(): Promise<RegistrationSettings> {
        return await apiGet<RegistrationSettings>('/api/v1/registration-settings');
    }

    async update(settings: Partial<RegistrationSettings>): Promise<RegistrationSettings> {
        return await apiPut<RegistrationSettings>('/api/v1/registration-settings', settings);
    }

    async getDates(): Promise<RegistrationDates> {
        return await apiGet<RegistrationDates>('/api/v1/registration-settings/dates');
    }

    async updateDates(dates: RegistrationDates): Promise<RegistrationDates> {
        return await apiPut<RegistrationDates>('/api/v1/registration-settings/dates', dates);
    }
}
