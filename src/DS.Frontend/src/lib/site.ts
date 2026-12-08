const dateTimeFormat = new Intl.DateTimeFormat("da-DK", { dateStyle: "medium", timeStyle: "short" });

const slugReplacements: Record<string, string> = { "æ": "ae", "ø": "o", "å": "a" };

export const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*(?:\/[a-z0-9]+(?:-[a-z0-9]+)*)*$/;

export function formatSiteDateTime(value: string): string {
    return dateTimeFormat.format(new Date(value));
}

export function slugify(text: string): string {
    return text
        .toLowerCase()
        .replace(/[æøå]/g, (letter) => slugReplacements[letter] ?? "")
        .normalize("NFD")
        .replace(/[̀-ͯ]/g, "")
        .replace(/[^a-z0-9]+/g, "-")
        .replace(/^-+|-+$/g, "")
        .slice(0, 200);
}

export function toDateTimeLocal(value: string | null): string {
    if (!value) return "";

    const date = new Date(value);
    const offset = date.getTimezoneOffset() * 60000;

    return new Date(date.getTime() - offset).toISOString().slice(0, 16);
}

export function fromDateTimeLocal(value: string): string | null {
    return value ? new Date(value).toISOString() : null;
}
