const dkk = new Intl.NumberFormat("da-DK", {
    style: "currency",
    currency: "DKK",
    minimumFractionDigits: 0,
    maximumFractionDigits: 2
});

export function formatDkk(value: number): string {
    return dkk.format(value);
}
