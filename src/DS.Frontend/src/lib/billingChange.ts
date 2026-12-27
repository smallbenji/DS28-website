import type { BillingChange } from "@/Services/ParticipantBillingService";

const signedCurrency = new Intl.NumberFormat("da-DK", {
    style: "currency",
    currency: "DKK",
    maximumFractionDigits: 0,
    signDisplay: "exceptZero"
});
const signedNumber = new Intl.NumberFormat("da-DK", { signDisplay: "exceptZero" });

export function signedAmount(value: number | null): string {
    return value === null ? "Kan ikke beregnes" : signedCurrency.format(value);
}

export function signedCount(value: number): string {
    return signedNumber.format(value);
}

export function countChanges(change: BillingChange): string[] {
    const lines: string[] = [];
    if (change.fullWeekCount !== 0) lines.push(`Hel uge ${signedCount(change.fullWeekCount)}`);
    if (change.halfWeekCount !== 0) lines.push(`Halv uge ${signedCount(change.halfWeekCount)}`);
    if (change.singleDayScoutCount !== 0 || change.singleDayCount !== 0) {
        lines.push(`Enkelte dage ${signedCount(change.singleDayScoutCount)} (${signedCount(change.singleDayCount)} dage)`);
    }

    return lines;
}
