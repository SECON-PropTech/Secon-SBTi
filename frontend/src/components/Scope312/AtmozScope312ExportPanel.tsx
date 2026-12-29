import { useEffect, useState } from "react";
import { FileSpreadsheet, Copy, Info, TriangleAlert, ChevronDown, PackageOpen, } from "lucide-react";
import { getAtmozScope312Export } from "../../Services/atmozScope312ExportService";
import type { AtmozScope312ExportResponse, } from "../../types/atmozScope312Export";

import { copyTextToClipboard, type DecimalSeparator, } from "../../utils/excelClipboard";
import { toAtmozScope312Tsv } from "../../utils/atmozScope312Clipboard";

type Props = {
    year: number;
    decimalSeparator: DecimalSeparator;
};

const ATMOZ_TAB = "3.12 Slutbehandling sålda prod.";
const FIRST_DATA_CELL = "B15";

function formatWeight(value: number): string {
    return value.toLocaleString("sv-SE", {
        maximumFractionDigits: 6,
    });
}

export default function AtmozScope312ExportPanel({
    year,
    decimalSeparator,
}: Props) {
    const [data, setData] =
        useState<AtmozScope312ExportResponse | null>(null);
    const [loadError, setLoadError] = useState("");
    const [copyMessage, setCopyMessage] = useState("");
    const [copyError, setCopyError] = useState("");

    // Fetch export data for the selected year.
    useEffect(() => {
        const controller = new AbortController();

        async function loadExport() {
            try {
                const result = await getAtmozScope312Export(
                    year,
                    controller.signal
                );

                if (!controller.signal.aborted) {
                    setData(result);
                }
            } catch (error: unknown) {
                if (!controller.signal.aborted) {
                    setLoadError(
                        error instanceof Error
                            ? error.message
                            : "Kunde inte hämta exportunderlaget."
                    );
                }
            }
        }

        loadExport();

        return () => controller.abort();
    }, [year]);

    async function handleCopy() {
        if (!data) return;

        setCopyMessage("");
        setCopyError("");

        try {
            await copyTextToClipboard(
                toAtmozScope312Tsv(data.rows, decimalSeparator)
            );

            setCopyMessage(
                `Kopierat. Klistra in i cell ${FIRST_DATA_CELL} på fliken "${ATMOZ_TAB}".`
            );
        } catch (error: unknown) {
            setCopyError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte kopiera raderna."
            );
        }
    }

    return (
        <section className="exports-box mb-4" aria-labelledby="scope312-export-heading">
            <div className="exports-section-header">
                <div className="exports-icon">
                    <FileSpreadsheet size={22} />
                </div>

                <h2 id="scope312-export-heading" className="fs-5 mb-0">3.12 Slutbehandling av sålda produkter</h2>
            </div>

            {loadError ? (
                <div className="alert alert-danger" role="alert">
                    {loadError}
                </div>
            ) : data === null || data.year !== year ? (
                <p>Hämtar rader till Atmoz...</p>
            ) : (
                <>
                    {data.rows.length === 0 ? (
                        <div className="exports-empty">
                            <PackageOpen size={32} aria-hidden="true" />

                            <h3 className="fs-6 fw-semibold mb-1">Inga materialrader hittades</h3>
                            <p className="mb-0">Det finns inga materialrader med positiv vikt att exportera för {year}.</p>
                        </div>
                    ) : (
                        <>
                            <div className="exports-summary">
                                <div className="exports-summary-card">
                                    <span className="exports-summary-label">Rader att exportera</span>
                                    <span className="exports-summary-value">{data.rows.length}</span>
                                </div>

                                <div className="exports-summary-card">
                                    <span className="exports-summary-label">Total känd materialvikt</span>
                                    <span className="exports-summary-value">{formatWeight(data.totalWeightKg)} kg</span>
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

                            <button type="button" className="exports-button mb-3" onClick={handleCopy}>
                                <Copy size={16} />
                                Kopiera {data.rows.length} rader
                            </button>

                            {copyMessage && (
                                <div className="alert alert-success mt-2" role="status">
                                    {copyMessage}
                                </div>
                            )}

                            {copyError && (
                                <div className="alert alert-danger mt-2" role="alert">
                                    {copyError}
                                </div>
                            )}
                        </>
                    )}

                    {data.productsWithoutMaterials.length > 0 && (
                        <details className="exports-warning">
                            <summary>
                                <TriangleAlert size={20} aria-hidden="true" />

                                <div className="exports-warning-title">
                                    <div className="fw-medium">
                                        Produkter som saknar material
                                        ({data.productsWithoutMaterials.length})
                                    </div>

                                    <div className="small">
                                        Produkterna ingår inte i exportvikten.
                                    </div>
                                </div>

                                <ChevronDown size={20} className="exports-warning-chevron" aria-hidden="true"/>
                            </summary>

                            <ul className="exports-warning-list">
                                {data.productsWithoutMaterials.map(
                                    (name, index) => (
                                        <li key={index}>{name}</li>
                                    )
                                )}
                            </ul>
                        </details>
                    )}

                    <div className="exports-instructions mt-3">
                        <Info size={20} aria-hidden="true" />

                        <div>
                            <h3 className="fs-6 mb-2">Viktigt att tänka på
                            </h3>

                            <ul className="mb-0">
                                <li>Typ av avfall använder materialnamnen från systemet. 
                                    Kontrollera att de motsvarar kategorierna i Atmoz.
                                </li>
                                <li>Land lämnas tomt eftersom uppgiften saknas i systemet.</li>
                                <li>
                                    Uppmätt/uppskattat följer registreringarna.
                                    Materialvikternas kvalitet behöver kontrolleras separat.
                                </li>
                            </ul>
                        </div>
                    </div>
                </>
            )}
        </section>
    );
}