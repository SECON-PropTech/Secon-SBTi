import type { MobigoImportResponse, MobigoLinesSummary } from "../../../types/mobigoImport";
import { formatNumber } from "../../../utils/format";
import ImportSummary from "../shared/ImportSummary";
import ImportDetails from "../shared/ImportDetails";

const blockerTexts: Record<string, string> = {
  FileAlreadyImported: "Filen har redan importerats.",
  ReconciliationFailed: "Summorna i filen stämmer inte, se avvikelserna nedan.",
  InvalidRows: "Några rader kan inte sparas, se avvikelserna nedan.",
  NothingToImport: "Filen innehåller inga rader som inte redan är importerade.",
};

const warningTexts: Record<string, string> = {
  RowsSkipped: "Filen har rader som inte sparas, t.ex. arbete, hyra och resor utan artikelnummer. Se listan längst ned.",
  ChangedSinceImport: "Några rader har importerats tidigare med ett annat antal. De ändras inte, se listan nedan.",
};

const issueTexts: Record<string, string> = {
  TotalMissing: "Raden SUMMA: saknas",
  TotalMismatch: "Summan av kolumnen Summa stämmer inte med raden SUMMA:",
  AmountMismatch: "Antal × Á-pris med rabatt stämmer inte med Summa",
  WorkOrderMissing: "Uppdrag saknas",
  DeliveryDateMissing: "Leveransdatum saknas",
  QuantityMissing: "Antal saknas",
  QuantityNegative: "Antal är negativt",
};

const skipReasonTexts: Record<string, string> = {
  WithoutArticleNumber: "Inget artikelnummer",
  NotFinished: "Uppdraget är inte klart",
  OtherUnit: "Annan enhet än st",
};

function formatSek(amount: number): string {
  return amount.toLocaleString("sv-SE", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " kr";
}

type MobigoPreviewProps = {
  result: MobigoImportResponse;
  isImported: boolean;
};

function MobigoPreview({ result, isImported }: MobigoPreviewProps) {
    return (
      <div className="imports-box mb-4">
        <h2 className="fs-4 mb-4">{isImported ? "Importresultat" : "Förhandsgranskning"}</h2>

        {/* Import summary */}
        <ImportSummary
            items={[
                {
                    label: isImported ? "Sparade rader" : "Rader att spara",
                    value: formatNumber(result.toImport.lines),
                },
                {
                    label: isImported ? "Antal importerade produkter" : "Antal produkter att importera",
                    value: formatNumber(result.toImport.quantity),
                },
                {
                    label: "Redan importerade rader",
                    value: formatNumber(result.alreadyImported.rows),
                },
                {
                    label: isImported ? "Nya produkter skapade" : "Nya produkter",
                    value: formatNumber(result.newProducts.length),
                },
            ]}
        />

      {/* Blockers */}
      {result.blockers.map((code) => (
        <div key={code} className="alert alert-danger">
          {blockerTexts[code] ?? code}
          {code === "FileAlreadyImported" && result.previousImport && (
            <> Importerad {new Date(result.previousImport.importedAt).toLocaleString("sv-SE")} av {result.previousImport.importedBy}.</>
          )}
        </div>
      ))}

      {/* Warnings */}
      {result.warnings.map((code) => (
        <div key={code} className="alert alert-warning">{warningTexts[code] ?? code}</div>
      ))}

    {/* File information */}
    <ImportDetails title="Filinformation">
        <table className="table table-sm w-auto">
            <tbody>
                <tr>
                    <th>Fil</th>
                    <td>{result.fileName}</td>
                </tr>
                <tr>
                    <th>Leveransdatum</th>
                    <td>{result.deliveryDateFrom ?? "–"} – {result.deliveryDateTo ?? "–"}</td>
                </tr>
                <tr>
                    <th>Summa i filen</th>
                    <td>{formatSek(result.total)}</td>
                </tr>
                <tr>
                    <th>Raden SUMMA:</th>
                    <td>{result.fileTotal === null ? "saknas" : formatSek(result.fileTotal)}</td>
                </tr>
                {result.importBatchId && (
                    <tr>
                        <th>Import-id</th>
                        <td>{result.importBatchId}</td>
                    </tr>
                )}
            </tbody>
        </table>
    </ImportDetails>

    {/* Detailed import summary */}
    <ImportDetails title="Detaljerad sammanställning">
        <table className="table table-sm">
            <thead>
                <tr>
                    <th></th>
                    <th className="text-end">Rader i filen</th>
                    <th className="text-end">Rader som sparas</th>
                    <th className="text-end">Antal</th>
                </tr>
            </thead>
            <tbody>
                <SummaryRow label={isImported ? "Importerade" : "Importeras"} summary={result.toImport}/>
                <SummaryRow label="Redan importerade (hoppas över)" summary={result.alreadyImported}/>
                <tr>
                    <th>Sparas inte</th>
                    <td className="text-end">
                        {formatNumber(result.skippedRows.length)}
                    </td>
                    <td></td>
                    <td></td>
                </tr>
            </tbody>
        </table>
    </ImportDetails>

    {/* Issues */}
    {result.issues.length > 0 && (
        <>
            <h3 className="fs-5">Avvikelser i filen</h3>
            <ul>
                {result.issues.map((issue) => (
                    <li key={issue.rowNumber + issue.code}>Rad {issue.rowNumber}: {issueTexts[issue.code] ?? issue.code}</li>
                ))}
            </ul>
        </>
    )}

    {/* Changed lines */}
    {result.changedLines.length > 0 && (
        <ImportDetails
            title="Ändrade sedan tidigare import, ändras inte"
            count={result.changedLines.length}
        >
            <table className="table table-sm">
                <thead>
                    <tr>
                        <th>Rad</th>
                        <th>Uppdrag</th>
                        <th>Artikelnr</th>
                        <th>Produkt</th>
                        <th>Leveransdatum</th>
                        <th className="text-end">Antal i filen</th>
                        <th className="text-end">Antal sparat</th>
                    </tr>
                </thead>
                <tbody>
                    {result.changedLines.map((line) => (
                        <tr key={line.rowNumbers.join("+")}>
                            <td>{line.rowNumbers.join(", ")}</td>
                            <td>{line.workOrder}</td>
                            <td>{line.articleNumber}</td>
                            <td>{line.productName}</td>
                            <td>{line.deliveryDate}</td>
                            <td className="text-end">{formatNumber(line.quantity)}</td>
                            <td className="text-end">{formatNumber(line.importedQuantity)}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </ImportDetails>
    )}
    {/* New products */}
    {result.newProducts.length > 0 && (
        <ImportDetails
            title={isImported ? "Nya produkter skapade" : "Nya produkter"}
            count={result.newProducts.length}
        >
            <ul className="mb-0">
                {result.newProducts.map((product) => (
                    <li key={product.articleNumber}>
                        {product.articleNumber} {product.name}
                    </li>
                ))}
            </ul>
        </ImportDetails>
    )}

    {/* Lines to import */}
    {result.linesToImport.length > 0 && (
        <ImportDetails
            title={isImported ? "Sparade rader" : "Rader som sparas"}
            count={result.linesToImport.length}
        >
            <table className="table table-sm">
                <thead>
                    <tr>
                        <th>Rad</th>
                        <th>Uppdrag</th>
                        <th>Artikelnr</th>
                        <th>Produkt</th>
                        <th>Leveransdatum</th>
                        <th className="text-end">Antal</th>
                        <th>Ny produkt</th>
                    </tr>
                </thead>
                <tbody>
                    {result.linesToImport.map((line) => (
                        <tr key={line.rowNumbers.join("+")}>
                            <td>{line.rowNumbers.join(", ")}</td>
                            <td>{line.workOrder}</td>
                            <td>{line.articleNumber}</td>
                            <td>{line.productName}</td>
                            <td>{line.deliveryDate}</td>
                            <td className="text-end">{formatNumber(line.quantity)}</td>
                            <td>{line.isNewProduct ? "Ja" : ""}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </ImportDetails>
    )}

    {/* Skipped rows */}
    {result.skippedRows.length > 0 && (
        <ImportDetails
            title="Rader som inte sparas"
            count={result.skippedRows.length}
        >
            <table className="table table-sm">
                <thead>
                    <tr>
                        <th>Rad</th>
                        <th>Orsak</th>
                        <th>Uppdrag</th>
                        <th>Status</th>
                        <th>Artikelnr</th>
                        <th>Namn</th>
                        <th>Leveransdatum</th>
                        <th className="text-end">Antal</th>
                        <th>Enhet</th>
                    </tr>
                </thead>
                <tbody>
                    {result.skippedRows.map((row) => (
                        <tr key={row.rowNumber}>
                            <td>{row.rowNumber}</td>
                            <td>{skipReasonTexts[row.reason] ?? row.reason}</td>
                            <td>{row.workOrder}</td>
                            <td>{row.status ?? ""}</td>
                            <td>{row.articleNumber ?? ""}</td>
                            <td>{row.name ?? ""}</td>
                            <td>{row.deliveryDate ?? ""}</td>
                            <td className="text-end">
                                {row.quantity === null ? "" : formatNumber(row.quantity)}
                            </td>
                            <td>{row.unit ?? ""}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </ImportDetails>
    )}
</div>
    );
}
type SummaryRowProps = {
  label: string;
  summary: MobigoLinesSummary;
};

function SummaryRow({ label, summary }: SummaryRowProps) {
  return (
    <tr>
      <th>{label}</th>
      <td className="text-end">{formatNumber(summary.rows)}</td>
      <td className="text-end">{formatNumber(summary.lines)}</td>
      <td className="text-end">{formatNumber(summary.quantity)}</td>
    </tr>
  );
}

export default MobigoPreview;