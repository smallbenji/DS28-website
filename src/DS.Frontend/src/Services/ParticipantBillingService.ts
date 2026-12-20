import { apiGet } from '@/lib/api';
import type { ParticipantPrices } from '@/Services/ParticipantPriceService';
import type { District } from '@/types/group.types';

export interface ParticipantBillingLine {
    fullWeekCount: number;
    halfWeekCount: number;
    singleDayScoutCount: number;
    singleDayCount: number;
    fullWeekAmountDkk: number | null;
    halfWeekAmountDkk: number | null;
    singleDayAmountDkk: number | null;
    totalAmountDkk: number;
    isMissingPrice: boolean;
    scoutsWithoutDays: number;
}

export interface ParticipantBillingGroup extends ParticipantBillingLine {
    groupId: number;
    groupName: string;
    district: District;
}

export interface ParticipantBilling {
    prices: ParticipantPrices;
    groups: ParticipantBillingGroup[];
    totals: ParticipantBillingLine;
}

function toOptionalNumber(value: number | string | null): number | null {
    return value == null ? null : Number(value);
}

function toLine<T extends ParticipantBillingLine>(line: T): T {
    return {
        ...line,
        fullWeekCount: Number(line.fullWeekCount),
        halfWeekCount: Number(line.halfWeekCount),
        singleDayScoutCount: Number(line.singleDayScoutCount),
        singleDayCount: Number(line.singleDayCount),
        fullWeekAmountDkk: toOptionalNumber(line.fullWeekAmountDkk),
        halfWeekAmountDkk: toOptionalNumber(line.halfWeekAmountDkk),
        singleDayAmountDkk: toOptionalNumber(line.singleDayAmountDkk),
        totalAmountDkk: Number(line.totalAmountDkk),
        scoutsWithoutDays: Number(line.scoutsWithoutDays)
    };
}

export default class ParticipantBillingService {
    async get(): Promise<ParticipantBilling> {
        const billing = await apiGet<ParticipantBilling>('/api/v1/finance/billing');

        return {
            prices: {
                fullWeek: toOptionalNumber(billing.prices.fullWeek),
                halfWeek: toOptionalNumber(billing.prices.halfWeek),
                day: toOptionalNumber(billing.prices.day)
            },
            groups: billing.groups.map(group => ({ ...toLine(group), groupId: Number(group.groupId) })),
            totals: toLine(billing.totals)
        };
    }
}
