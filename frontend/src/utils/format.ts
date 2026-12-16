//small function for displaying numbers in swedish format.
//located in utils/ so that all components + other scopes can use them.

// Building the formatter once is much faster than letting toLocaleString build a new
// one on every call. It matters on tables with many rows.
const numberFormat = new Intl.NumberFormat("sv-SE");

const dateFormat = new Intl.DateTimeFormat("sv-SE", {
    day: "numeric",
    month: "short",
    year: "numeric",
});

// 814710 -> 814 710
export function formatNumber(number: number): string {
    return numberFormat.format(number);
}

// 2025-04-01 -> 1 apr 2025
export function formatDate(date: string): string {
    return dateFormat.format(new Date(date));
}
