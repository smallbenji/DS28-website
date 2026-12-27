import { apiGet, apiPost } from "@/lib/api";

export type FinanceKind = "Income" | "Expense";

export interface FinanceCategoryDto {
    id: number;
    kind: FinanceKind;
    parentId: number | null;
    name: string;
    version: number;
}

export interface FinanceParticipantPaymentDto {
    isMissingPrice: boolean;
    scoutsWithoutDays: number;
}

export interface FinanceReservationDto {
    amountDkk: number;
    orderCount: number;
    hasMissingPrice: boolean;
}

export interface FinanceEntryDto {
    id: number;
    categoryId: number;
    activityId: number | null;
    name: string;
    budgetDkk: number | null;
    expectedDkk: number | null;
    actualDkk: number | null;
    participantPayment: FinanceParticipantPaymentDto | null;
    reservation: FinanceReservationDto | null;
    version: number;
}

export interface FinanceTreeDto {
    categories: FinanceCategoryDto[];
    entries: FinanceEntryDto[];
}

export interface FinanceEntryCreateDto {
    categoryId: number;
    name: string;
    budgetDkk: number | null;
    actualDkk: number | null;
    isParticipantPayment: boolean;
}

function toEntry(entry: FinanceEntryDto): FinanceEntryDto {
    return {
        ...entry,
        participantPayment: entry.participantPayment && {
            isMissingPrice: entry.participantPayment.isMissingPrice,
            scoutsWithoutDays: Number(entry.participantPayment.scoutsWithoutDays)
        },
        reservation: entry.reservation && {
            amountDkk: Number(entry.reservation.amountDkk),
            orderCount: Number(entry.reservation.orderCount),
            hasMissingPrice: entry.reservation.hasMissingPrice
        }
    };
}

export default class FinanceTreeService {
    async getTree(): Promise<FinanceTreeDto> {
        const tree = await apiGet<FinanceTreeDto>("/api/v1/finance/tree");

        return { ...tree, entries: tree.entries.map(toEntry) };
    }

    async createEntry(data: FinanceEntryCreateDto): Promise<FinanceEntryDto> {
        return toEntry(await apiPost<FinanceEntryDto>("/api/v1/finance/tree/entries", data));
    }
}
