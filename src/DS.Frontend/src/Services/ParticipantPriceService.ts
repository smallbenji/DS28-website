import { apiGet, apiPut } from '@/lib/api';

export interface ParticipantPrices {
    fullWeek: number | null;
    halfWeek: number | null;
    day: number | null;
}

export default class ParticipantPriceService {
    async get(): Promise<ParticipantPrices> {
        return await apiGet<ParticipantPrices>('/api/v1/participant-prices');
    }

    async update(prices: ParticipantPrices): Promise<ParticipantPrices> {
        return await apiPut<ParticipantPrices>('/api/v1/participant-prices', prices);
    }
}
