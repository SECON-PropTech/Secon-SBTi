// Helpers for copying rows from the website and pasting them into Excel.
// Excel splits plain text on tabs (columns) and line breaks (rows).

export type ExcelCell = string | number | null;

// The user chooses the decimal separator to match their spreadsheet settings.
export type DecimalSeparator = "," | ".";

// Uses the browser's locale as the initial guess.
export function guessDecimalSeparator(): DecimalSeparator {
    const decimal = new Intl.NumberFormat()
        .formatToParts(1.5)
        .find((part) => part.type === "decimal")?.value;

    return decimal === "." ? "." : ",";
}

// Formats numeric values with up to two decimals, without thousands separators.
export function formatExcelNumber(
    value: number,
    decimalSeparator: DecimalSeparator
): string {
    const [whole, decimals] = value.toFixed(2).split(".");
    const trimmed = decimals.replace(/0+$/, "");

    return trimmed === ""
        ? whole
        : `${whole}${decimalSeparator}${trimmed}`;
}

// Keeps a text value inside one cell.
function toExcelText(value: string): string {
    const singleLine = value.replace(/[\t\r\n]+/g, " ").trim();

    // Prevent text from being interpreted as an Excel formula.
    return /^[=+\-@]/.test(singleLine)
        ? `'${singleLine}`
        : singleLine;
}

// Turns rows into tab-separated text.
export function toExcelTsv(
    rows: ExcelCell[][],
    decimalSeparator: DecimalSeparator
): string {
    return rows
        .map((row) =>
            row
                .map((cell) => {
                    if (cell === null) return "";

                    if (typeof cell === "number") {
                        return formatExcelNumber(cell, decimalSeparator);
                    }

                    return toExcelText(cell);
                })
                .join("\t")
        )
        .join("\r\n");
}

// Copies plain text to preserve the template's formatting and dropdown lists.
export async function copyTextToClipboard(text: string): Promise<void> {
    if (!navigator.clipboard) {
        throw new Error(
            "Webbläsaren tillåter inte kopiering på den här sidan. Öppna sidan via https."
        );
    }

    try {
        await navigator.clipboard.writeText(text);
    } catch {
        throw new Error(
            "Kunde inte kopiera till urklipp. Klicka på sidan och försök igen."
        );
    }
}