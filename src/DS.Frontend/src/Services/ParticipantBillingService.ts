import { apiGet, apiPost } from '@/lib/api';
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
    isDeleted: boolean;
    latestBasis: BillingBasis | null;
    change: BillingChange | null;
}

export interface BillingChange {
    hasChanges: boolean;
    fullWeekCount: number;
    halfWeekCount: number;
    singleDayScoutCount: number;
    singleDayCount: number;
    amountDkk: number | null;
}

export interface BillingBasis {
    id: number;
    groupId: number;
    fullWeekCount: number;
    halfWeekCount: number;
    singleDayScoutCount: number;
    singleDayCount: number;
    fullWeekPriceDkk: number | null;
    halfWeekPriceDkk: number | null;
    dayPriceDkk: number | null;
    totalAmountDkk: number;
    createdAt: string;
    createdByName: string | null;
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

function toBasis(basis: BillingBasis): BillingBasis {
    return {
        ...basis,
        id: Number(basis.id),
        groupId: Number(basis.groupId),
        fullWeekCount: Number(basis.fullWeekCount),
        halfWeekCount: Number(basis.halfWeekCount),
        singleDayScoutCount: Number(basis.singleDayScoutCount),
        singleDayCount: Number(basis.singleDayCount),
        fullWeekPriceDkk: toOptionalNumber(basis.fullWeekPriceDkk),
        halfWeekPriceDkk: toOptionalNumber(basis.halfWeekPriceDkk),
        dayPriceDkk: toOptionalNumber(basis.dayPriceDkk),
        totalAmountDkk: Number(basis.totalAmountDkk)
    };
}

function toGroup(group: ParticipantBillingGroup): ParticipantBillingGroup {
    return {
        ...toLine(group),
        groupId: Number(group.groupId),
        latestBasis: group.latestBasis && toBasis(group.latestBasis),
        change: group.change && {
            hasChanges: group.change.hasChanges,
            fullWeekCount: Number(group.change.fullWeekCount),
            halfWeekCount: Number(group.change.halfWeekCount),
            singleDayScoutCount: Number(group.change.singleDayScoutCount),
            singleDayCount: Number(group.change.singleDayCount),
            amountDkk: toOptionalNumber(group.change.amountDkk)
        }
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
            groups: billing.groups.map(toGroup),
            totals: toLine(billing.totals)
        };
    }

    async getBases(groupId: number): Promise<BillingBasis[]> {
        const bases = await apiGet<BillingBasis[]>(`/api/v1/finance/billing/${groupId}/bases`);

        return bases.map(toBasis);
    }

    async saveBasis(group: ParticipantBillingGroup): Promise<void> {
        await apiPost(`/api/v1/finance/billing/${group.groupId}/bases`, {
            fullWeekCount: group.fullWeekCount,
            halfWeekCount: group.halfWeekCount,
            singleDayScoutCount: group.singleDayScoutCount,
            singleDayCount: group.singleDayCount,
            totalAmountDkk: group.totalAmountDkk
        });
    }
}
