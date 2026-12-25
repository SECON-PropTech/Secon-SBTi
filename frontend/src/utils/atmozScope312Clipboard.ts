import type { AtmozScope312Row } from "../types/atmozScope312Export";
import {
    toExcelTsv,
    type DecimalSeparator,
    type ExcelCell,
} from "./excelClipboard.ts";

export function toAtmozScope312Tsv(
    rows: AtmozScope312Row[],
    decimalSeparator: DecimalSeparator
): string {
    const cells: ExcelCell[][] = rows.map((row) => [
        row.orgLevel1,                         // B
        row.orgLevel2,                         // C
        row.orgLevel3,                         // D
        row.country,                           // E
        row.productType,                       // F
        row.wasteType,                         // G
        row.wasteTreatment,                    // H
        // Preserve weight precision instead of rounding to currency precision.
        String(row.weightKg).replace(".", decimalSeparator), // I
        row.measuredOrEstimated,               // J
        row.comment,                           // K
    ]);

    return toExcelTsv(cells, decimalSeparator);
}