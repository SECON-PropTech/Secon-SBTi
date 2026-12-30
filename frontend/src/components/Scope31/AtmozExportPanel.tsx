import { useEffect, useState } from "react";
import { FileSpreadsheet, Copy, Info, TriangleAlert, ChevronDown, PackageOpen } from "lucide-react";
import { getAtmozPurchasedGoodsExport } from "../../Services/atmozExportService";
import type { AtmozPurchasedGoodRow, AtmozPurchasedGoodsExport } from "../../types/atmozExport";
import {
    copyTextToClipboard,
    toExcelTsv,
    type DecimalSeparator,
    type ExcelCell,
} from "../../utils/excelClipboard";

// Columns B–M on the Atmoz tab, in the order they are pasted. The tab is protected and only
// B–M can be edited, so the copied block must be exactly these 12 columns.
function toAtmozCells(row: AtmozPurchasedGoodRow): ExcelCell[] {
    return [
        row.orgLevel1,           // B  Org. nivå 1
        row.orgLevel2,           // C  Org. nivå 2
        row.orgLevel3,           // D  Org. nivå 3
        row.supplier,            // E  Leverantör
        row.productionRegion,    // F  Produktionsland/ Region
        row.category,            // G  Kategori
        row.goods,               // H  Vara
        row.specification,       // I  Specifikation (valfritt)
        row.activityData,        // J  Aktivitetsdata
        row.unit,                // K  Enhet
        row.measuredOrEstimated, // L  Uppmätt/ uppskattat?
        row.comment,             // M  Kommentar
    ];
}

const ATMOZ_TAB = "3.1 Köpta varor";
const FIRST_DATA_CELL = "B15";

function formatAmount(value: number) {
    return value.toLocaleString("sv-SE", { maximumFractionDigits: 2 });
}

type Props = {
    year: string;
    decimalSeparator: DecimalSeparator;
};

/** Lets the user copy the year's purchased goods and paste them into the Atmoz collection file. */
export default function AtmozExportPanel({ year, decimalSeparator }: Props) {
    const [exportData, setExportData] = useState<AtmozPurchasedGoodsExport | null>(null);
    const [loadError, setLoadError] = useState("");
    const [copyMessage, setCopyMessage] = useState("");
    const [copyError, setCopyError] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        getAtmozPurchasedGoodsExport(year, controller.signal)
            .then((data) => {
                if (!controller.signal.aborted) setExportData(data);
            })
            .catch((cause) => {
                if (!controller.signal.aborted) setLoadError(cause instanceof Error ? cause.message : "Kunde inte hämta raderna till Atmoz.");
            });

        return () => controller.abort();
    }, [year]);

    const rows = exportData?.rows ?? [];
    const rowsWithoutCategory = rows.filter((row) => row.category === null);
    const negativeRows = rows.filter((row) => row.activityData < 0);

    // Lets the user check the export against the annual summary on the Scope 3.1 page.
    const totals = new Map<string, number>();
    for (const row of rows) {
        totals.set(row.unit, (totals.get(row.unit) ?? 0) + row.activityData);
    }

    async function handleCopy() {
        setCopyMessage("");
        setCopyError("");

        try {
            await copyTextToClipboard(toExcelTsv(rows.map(toAtmozCells), decimalSeparator));
            setCopyMessage(`Kopierat. Klistra in i cell ${FIRST_DATA_CELL} på fliken "${ATMOZ_TAB}".`);
        } catch (cause) {
            setCopyError(cause instanceof Error ? cause.message : "Kunde inte kopiera raderna.");
        }
    }

    return (
        <section className="exports-box mb-4" aria-labelledby="atmoz-export-goods-heading">
            <div className="exports-section-header">
                <div className="exports-icon">
                    <FileSpreadsheet size={22} />
                </div>
                <h2 id="atmoz-export-goods-heading" className="fs-5 mb-0">{ATMOZ_TAB}</h2>
            </div>

            {loadError ? (
                <div className="alert alert-danger" role="alert">{loadError}</div>
            ) : exportData === null || exportData.year !== Number(year) ? (
                <p>Hämtar rader till Atmoz...</p>
            ) : rows.length === 0 ? (
                <div className="exports-empty">
                    <PackageOpen size={32} aria-hidden="true" />
                    <h3 className="fs-6 fw-semibold mb-1">Inga köpta varor hittades</h3>
                    <p className="mb-0">Det finns inga exporterbara köpta varor för {year}.</p>
                </div>
            ) : (
                <>
                    <div className="exports-summary">
                        <div className="exports-summary-card">
                            <span className="exports-summary-label">Rader att exportera</span>
                            <span className="exports-summary-value">{formatAmount(rows.length)}</span>
                        </div>

                        <div className="exports-summary-card">
                            <span className="exports-summary-label">Totalt belopp</span>
                            <span className="exports-summary-value">
                                {[...totals].map(([unit, total]) =>
                                    `${formatAmount(total)} ${unit}`
                                ).join(", ")}
                            </span>
                        </div>
                    </div>

                    <div className="exports-instructions">
                        <Info size={20} aria-hidden="true" />

                        <div>
                            <h3 className="fs-6 mb-2">Så exporterar du</h3>
                            <ol className="mb-0">
                                <li>Kopiera raderna med knappen nedan.</li>
                                <li>Öppna fliken "{ATMOZ_TAB}" i Atmoz insamlingsfil.</li>
                                <li>Klistra in i cell {FIRST_DATA_CELL}, eller i kolumn B på första tomma raden.</li>
                            </ol>
                        </div>
                    </div>

                    {/* The copy button comes before the warnings, which can be long. */}
                    <button type="button" className="exports-button mb-3" onClick={handleCopy}>
                        <Copy size={16} />
                        Kopiera {rows.length} rader
                    </button>
                    {copyMessage && <div className="alert alert-success mt-2" role="status">{copyMessage}</div>}
                    {copyError && <div className="alert alert-danger mt-2" role="alert">{copyError}</div>}

                    {rowsWithoutCategory.length > 0 && (
                        <details className="exports-warning">
                            <summary>
                                <TriangleAlert size={20} aria-hidden="true" />

                                <div className="exports-warning-title">
                                    <div className="fw-medium">
                                        Rader som saknar kategori ({rowsWithoutCategory.length})
                                    </div>
                                    <div className="small">
                                        Kopieras med tom kategori.
                                    </div>
                                </div>
                                <ChevronDown size={20} className="exports-warning-chevron" aria-hidden="true"/>
                            </summary>

                            <ul className="exports-warning-list">
                                {rowsWithoutCategory.map((row, index) => (
                                    <li key={index}>{row.supplier}: {formatAmount(row.activityData)} {row.unit}</li>
                                ))}
                            </ul>
                        </details>
                    )}

                    {negativeRows.length > 0 && (
                        <details className="exports-warning">
                            <summary>
                                <TriangleAlert size={20} aria-hidden="true" />

                                <div className="exports-warning-title">
                                    <div className="fw-medium">
                                        Negativa belopp ({negativeRows.length})
                                    </div>
                                    <div className="small">
                                        Kontrollera att de negativa beloppen är korrekta.
                                    </div>
                                </div>

                                <ChevronDown size={20} className="exports-warning-chevron" aria-hidden="true"/>
                            </summary>

                            <ul className="exports-warning-list">
                                {negativeRows.map((row, index) => (
                                    <li key={index}>
                                        {row.supplier}
                                        {row.category && ` (${row.category})`}:{" "}
                                        {formatAmount(row.activityData)} {row.unit}
                                    </li>
                                ))}
                            </ul>
                        </details>
                    )}
                </>
            )}
        </section>
    );
}
