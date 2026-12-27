import type { FinanceCategoryDto, FinanceEntryDto, FinanceKind, FinanceParticipantPaymentDto, FinanceReservationDto, FinanceTreeDto } from "@/Services/FinanceTreeService";

interface Amounts {
    budget: number | null;
    expected: number | null;
    reserved: number;
    actual: number | null;
}

export interface FinanceOverviewRow extends Amounts {
    key: string;
    name: string;
    depth: number;
    category: boolean;
    participantPayment: FinanceParticipantPaymentDto | null;
    reservation: FinanceReservationDto | null;
    entryId: number | null;
}

interface FinanceBranch extends Amounts {
    kind: FinanceKind;
    rows: FinanceOverviewRow[];
}

function addAmount(left: number | null, right: number | null): number | null {
    if (left === null && right === null) return null;
    return (left ?? 0) + (right ?? 0);
}

function total(rows: Amounts[]): Amounts {
    return rows.reduce<Amounts>((sum, row) => ({
        budget: addAmount(sum.budget, row.budget),
        expected: addAmount(sum.expected, row.expected),
        reserved: sum.reserved + row.reserved,
        actual: addAmount(sum.actual, row.actual)
    }), { budget: null, expected: null, reserved: 0, actual: null });
}

export function availableAmount(amounts: Amounts): number | null {
    return amounts.budget === null ? null : amounts.budget - amounts.reserved - (amounts.actual ?? 0);
}

function toOre(value: number | null): number | null {
    return value === null ? null : Math.round(value * 100);
}

function byName(a: { name: string; id: number }, b: { name: string; id: number }): number {
    return a.name.localeCompare(b.name, "da-DK") || a.id - b.id;
}

export function financeOverview(tree: FinanceTreeDto) {
    const children = new Map<number, FinanceCategoryDto[]>();
    const entries = new Map<number, FinanceEntryDto[]>();
    const roots: Record<FinanceKind, FinanceCategoryDto[]> = { Income: [], Expense: [] };

    for (const category of tree.categories) {
        if (category.parentId === null) {
            roots[category.kind].push(category);
        } else {
            const siblings = children.get(category.parentId) ?? [];
            siblings.push(category);
            children.set(category.parentId, siblings);
        }
    }

    for (const entry of tree.entries) {
        const siblings = entries.get(entry.categoryId) ?? [];
        siblings.push(entry);
        entries.set(entry.categoryId, siblings);
    }

    function categoryRows(category: FinanceCategoryDto, depth: number): { summary: FinanceOverviewRow; rows: FinanceOverviewRow[] } {
        const subcategories = (children.get(category.id) ?? []).sort(byName)
            .map(child => categoryRows(child, depth + 1));
        const items: FinanceOverviewRow[] = (entries.get(category.id) ?? []).sort(byName).map(entry => ({
            key: `entry-${entry.id}`,
            name: entry.name,
            depth: depth + 1,
            category: false,
            participantPayment: entry.participantPayment,
            budget: toOre(entry.budgetDkk),
            reservation: entry.reservation,
            entryId: entry.id,
            expected: toOre(entry.expectedDkk),
            reserved: toOre(entry.reservation?.amountDkk ?? 0) ?? 0,
            actual: toOre(entry.actualDkk)
        }));
        const amounts = total([...subcategories.map(branch => branch.summary), ...items]);
        const summary: FinanceOverviewRow = {
            key: `category-${category.id}`,
            name: category.name,
            depth,
            category: true,
            participantPayment: null,
            reservation: null,
            entryId: null,
            ...amounts
        };

        return { summary, rows: [summary, ...subcategories.flatMap(branch => branch.rows), ...items] };
    }

    function branch(kind: FinanceKind): FinanceBranch {
        const categories = roots[kind].sort(byName).map(root => categoryRows(root, 0));
        return { kind, rows: categories.flatMap(group => group.rows), ...total(categories.map(group => group.summary)) };
    }

    const income = branch("Income");
    const expense = branch("Expense");
    const participantPaymentEntry = tree.entries.find(entry => entry.participantPayment !== null) ?? null;
    const paymentUnknown = participantPaymentEntry !== null && participantPaymentEntry.actualDkk === null;
    return {
        income,
        expense,
        participantPaymentEntry,
        paymentUnknown,
        result: {
            budget: income.budget === null || expense.budget === null ? null : income.budget - expense.budget,
            actual: paymentUnknown || income.actual === null || expense.actual === null ? null : income.actual - expense.actual
        }
    };
}
