import { apiGet } from "@/lib/api";

export type FinanceKind = "Income" | "Expense";

export interface FinanceCategoryDto {
    id: number;
    kind: FinanceKind;
    parentId: number | null;
    name: string;
    version: number;
}

export interface FinanceEntryDto {
    id: number;
    categoryId: number;
    activityId: number | null;
    name: string;
    budgetDkk: number | null;
    actualDkk: number | null;
    version: number;
}

export interface FinanceTreeDto {
    categories: FinanceCategoryDto[];
    entries: FinanceEntryDto[];
}

export default class FinanceTreeService {
    async getTree(): Promise<FinanceTreeDto> {
        return await apiGet<FinanceTreeDto>("/api/v1/finance/tree");
    }
}
