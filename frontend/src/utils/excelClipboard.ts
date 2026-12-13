export type ExcelCell = string | number | null;
export type DecimalSeparator = "," | ".";

export function guessDecimalSeparator(): DecimalSeparator {
    const decimal = new Intl.NumberFormat()
        .formatToParts(1.5)
        .find((part) => part.type === "decimal")?.value;

    return decimal === "." ? "." : ",";
}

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

function toExcelText(value: string): string {
    const singleLine = value.replace(/[\t\r\n]+/g, " ").trim();

    // Prevent text from being interpreted as an Excel formula.
    return /^[=+\-@]/.test(singleLine)
        ? `'${singleLine}`
        : singleLine;
}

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