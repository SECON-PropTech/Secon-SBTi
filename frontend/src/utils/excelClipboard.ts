// Helpers for copying rows from the website and pasting them into Excel.
// Excel splits plain text on tabs (columns) and line breaks (rows).

export type ExcelCell = string | number | null;

// Excel reads pasted numbers with its own decimal separator. By default it follows the computer's
// region settings: comma on Swedish Windows, dot on English. The browser cannot read that setting,
// so the user chooses and the website only guesses the first time.
export type DecimalSeparator = "," | ".";

// The browser's language usually matches the computer's region, e.g. sv-SE gives "," and en-US gives ".".
export function guessDecimalSeparator(): DecimalSeparator {
    const decimal = new Intl.NumberFormat()
        .formatToParts(1.5)
        .find((part) => part.type === "decimal")?.value;

    return decimal === "." ? "." : ",";
}

// With ",": 176106.89 -> "176106,89", -1234.5 -> "-1234,5", 47260 -> "47260"
// toLocaleString() is not used here: in Swedish it adds non-breaking spaces and a "−" (U+2212)
// minus sign, and Excel then pastes the value as text.
export function formatExcelNumber(value: number, decimalSeparator: DecimalSeparator): string {
    const [whole, decimals] = value.toFixed(2).split(".");
    const trimmed = decimals.replace(/0+$/, "");
    return trimmed === "" ? whole : `${whole}${decimalSeparator}${trimmed}`;
}

// Keeps a text value inside one cell.
function toExcelText(value: string): string {
    const singleLine = value.replace(/[\t\r\n]+/g, " ").trim();

    // Excel reads text that starts with =, +, - or @ as a formula. The apostrophe makes it plain text.
    return /^[=+\-@]/.test(singleLine) ? `'${singleLine}` : singleLine;
}

/** Turns rows into tab-separated text that Excel pastes into one cell per value. */
export function toExcelTsv(rows: ExcelCell[][], decimalSeparator: DecimalSeparator): string {
    return rows
        .map((row) => row
            .map((cell) => {
                if (cell === null) return "";
                if (typeof cell === "number") return formatExcelNumber(cell, decimalSeparator);
                return toExcelText(cell);
            })
            .join("\t"))
        .join("\r\n");
}

/**
 * Copies plain text only. With HTML on the clipboard, Excel would also paste our formatting
 * and overwrite the Atmoz file's own formatting and dropdown lists.
 */
export async function copyTextToClipboard(text: string): Promise<void> {
    // The clipboard API only exists on https pages and on localhost.
    if (!navigator.clipboard) {
        throw new Error("Webbläsaren tillåter inte kopiering på den här sidan. Öppna sidan via https.");
    }

    try {
        await navigator.clipboard.writeText(text);
    } catch {
        throw new Error("Kunde inte kopiera till urklipp. Klicka på sidan och försök igen.");
    }
}
