import { useEffect, useState } from "react";
import { FileSpreadsheet, Copy, Info, TriangleAlert, ChevronDown, PackageOpen, } from "lucide-react";

import { getAtmozScope311Export } from "../../Services/atmozScope311ExportService";
import type { AtmozScope311Row, AtmozScope311ExportResponse, } from "../../types/atmozScope311Export";

import { copyTextToClipboard, toExcelTsv, type DecimalSeparator, type ExcelCell, } from "../../utils/excelClipboard";

const ATMOZ_TAB = "3.11 Användning av sålda prod.";
const FIRST_DATA_CELL = "B15";

type Props = {
    year: number;
    decimalSeparator: DecimalSeparator;
};

const missingFieldLabels: Record<string, string> = {
    kwh: "Energiförbrukning per år",
    lifetime: "Livslängd",
    group: "Produktgrupp",
};

const formatAmount = (value: number) =>
    value.toLocaleString("sv-SE", {
        maximumFractionDigits: 2,
    });

// Columns B–K in the Atmoz collection file
const toAtmozCells = (row: AtmozScope311Row): ExcelCell[] => [
    row.orgLevel1,
    row.orgLevel2,
    row.orgLevel3,
    row.country,
    row.productType,
    row.usage,
    row.activityData,
    row.unit,
    row.measuredOrEstimated,
    row.comment,
];

export default function AtmozScope311ExportPanel({
    year,
    decimalSeparator,
}: Props) {
    const [exportData, setExportData] =
        useState<AtmozScope311ExportResponse | null>(null);

    const [loadError, setLoadError] = useState("");
    const [copyMessage, setCopyMessage] = useState("");
    const [copyError, setCopyError] = useState("");

    useEffect(() => {
        const controller = new AbortController();

        async function loadExport() {
            try {
                const data = await getAtmozScope311Export(year, controller.signal);
                setExportData(data);
            } catch (error) {
                if (controller.signal.aborted) return;

                setLoadError(
                    error instanceof Error
                        ? error.message
                        : "Kunde inte hämta exportunderlaget."
                );
            }
        }

        void loadExport();

        return () => controller.abort();
    }, [year]);

    const rows = exportData?.rows ?? [];
    const incompleteProducts = exportData?.incompleteProducts ?? [];

    async function handleCopy() {
        setCopyMessage("");
        setCopyError("");

        try {
            const tsv = toExcelTsv(rows.map(toAtmozCells), decimalSeparator);
            await copyTextToClipboard(tsv);
            setCopyMessage(`Kopierat. Klistra in i cell ${FIRST_DATA_CELL} på fliken "${ATMOZ_TAB}".`);
        } catch {
            setCopyError("Kunde inte kopiera exportraderna.");
        }
    }

    return (
        <section className="exports-box mb-4">
            <div className="exports-section-header">
                <FileSpreadsheet size={22} />
                <h2>3.11 Användning av sålda produkter</h2>
            </div>

            {loadError && (
                <div className="alert alert-danger" role="alert">
                    {loadError}
                </div>
            )}

            {!exportData && !loadError && (
                <p role="status">Hämtar exportunderlag...</p>
            )}

            {exportData && (
                <>
                    {rows.length === 0 ? (
                        <div className="exports-empty">
                            <PackageOpen size={32} />
                            <p>Det finns inga rader att exportera för det valda året.</p>
                        </div>
                    ) : (
                        <>
                            <div className="exports-summary">
                                <div className="exports-summary-card">
                                    <span>Rader att exportera</span>
                                    <strong>{rows.length}</strong>
                                </div>

                                <div className="exports-summary-card">
                                    <span>Total energiförbrukning</span>
                                    <strong>
                                        {formatAmount(
                                            exportData.totalActivityKwh
                                        )}{" "}
                                        kWh
                                    </strong>
                                </div>
                            </div>

                            <div className="exports-instructions">
                                <Info size={20} />
                               
                                <div>
                                    <strong>Så exporterar du</strong>
                                    <ol>
                                        <li>Kopiera exportraderna.</li>
                                        <li>Öppna fliken "{ATMOZ_TAB}" i Atmoz insamlingsfil.</li>
                                        <li>Klistra in i cell{" "} {FIRST_DATA_CELL}, eller på första lediga raden i kolumn B.</li>
                                    </ol>
                                </div>
                            </div>

                            <button type="button" className="exports-button mb-3" onClick={handleCopy}>
                                <Copy size={18} />
                                Kopiera {rows.length} rader
                            </button>

                            {copyMessage && (
                                <div className="alert alert-success" role="status">
                                    {copyMessage}
                                </div>
                            )}

                            {copyError && (
                                <div className="alert alert-danger" role="alert">
                                    {copyError}
                                </div>
                            )}
                        </>
                    )}

                    {incompleteProducts.length > 0 && (
                        <details className="exports-warning">
                            <summary>
                                <TriangleAlert size={20} />

                                <div className="exports-warning-title">
                                    <strong>{incompleteProducts.length}{" "} produkter saknar uppgifter</strong>
                                    <small>Dessa produkter ingår inte i exporten.</small>
                                </div>

                                <ChevronDown size={20} className="exports-warning-chevron"/>
                            </summary>

                            <ul className="exports-warning-list">
                                {incompleteProducts.map((product) => (
                                    <li key={product.productId}>
                                        <strong>{product.name}</strong>
                                        {product.articleNo &&
                                            ` (${product.articleNo})`}
                                        {" – Saknar: "}
                                        {product.missing
                                            .map(
                                                (field) =>
                                                    missingFieldLabels[
                                                        field
                                                    ] ?? field
                                            )
                                            .join(", ")}
                                    </li>
                                ))}
                            </ul>
                        </details>
                    )}

                    <div className="exports-instructions mt-3">
                        <Info size={20} />

                        <div>
                            <strong>Viktigt att tänka på</strong>

                            <ul>
                                <li>Energiförbrukningen avser de sålda produkternas beräknade livslängd.</li>
                                <li>Produkterna grupperas efter produktgrupp och mätkvalitet.</li>
                                <li>Land lämnas tomt eftersom uppgiften saknas i exportunderlaget.</li>
                            </ul>
                        </div>
                    </div>
                </>
            )}
        </section>
    );
}