import type { VismaGoodsImportResponse } from "../../../types/vismaGoodsImport";
import { formatNumber } from "../../../utils/format";
import ImportSummary from "../shared/ImportSummary";
import ImportDetails from "../shared/ImportDetails";

const blockerTexts: Record<string, string> = {
  FileAlreadyImported: "Filen har redan importerats.",
  ReconciliationFailed: "Summorna i filen stämmer inte, se avvikelserna nedan.",
  DuplicateInvoiceNumber: "Samma fakturanummer (LevFktnr) finns på flera rader för samma konto i filen.",
  AccountsAlreadyRegisteredAsServices:
    "Några av kontona är redan registrerade som köpta tjänster för samma tid, så kostnaderna skulle räknas dubbelt. " +
    "Exportera huvudboken utan dem, eller ångra importen av resultatrapporten.",
  NothingToImport: "Filen innehåller inga leverantörsfakturor som inte redan är importerade.",
};

const warningTexts: Record<string, string> = {
  PreliminaryReport: "Rapporten är preliminär. Belopp som ändras i Visma efteråt uppdateras inte av en ny import.",
  RowsWithoutSupplier: "Filen har rader utan leverantör. De sparas inte.",
};

const issueTexts: Record<string, string> = {
  BalanceMismatch: "Saldot stämmer inte med raderna ovanför",
  TurnoverMismatch: "Summan av debet och kredit stämmer inte med omslutningen",
  TurnoverMissing: "Raden Omslutning saknas",
  ClosingBalanceMismatch: "Utgående saldo stämmer inte med transaktionerna",
  ClosingBalanceMissing: "Raden Utgående saldo saknas",
  DuplicateInvoiceNumber: "Fakturanumret finns på en tidigare rad för samma konto",
};

function formatSek(amount: number): string {
  return amount.toLocaleString("sv-SE", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " kr";
}

type VismaGoodsPreviewProps = {
  result: VismaGoodsImportResponse;
  isImported: boolean;
};

function VismaGoodsPreview({ result, isImported }: VismaGoodsPreviewProps) {
  return (
    <div className="imports-box mb-4">
        <h2 className="fs-4 mb-4">{isImported ? "Importresultat" : "Förhandsgranskning"}</h2>
    
    {/* Import summary */}
    <ImportSummary
        items={[
            {
                label: isImported ? "Importerade rader" : "Rader att importera",
                value: formatNumber(result.toImport.count),
            },
            {
                label: isImported ? "Importerat nettobelopp" : "Nettobelopp att importera",
                value: formatSek(result.toImport.netSek),
            },
            {
                label: "Redan importerade rader",
                value: formatNumber(result.alreadyImported.count),
            },
            {
                label: isImported ? "Nya leverantörer skapade" : "Nya leverantörer",
                value: formatNumber(result.newSuppliers.length),
            },
        ]}
    />

    {result.blockers.map((code) => (
        <div key={code} className="alert alert-danger">
            {blockerTexts[code] ?? code}
            {code === "FileAlreadyImported" && result.previousImport && (
            <> Importerad {new Date(result.previousImport.importedAt).toLocaleString("sv-SE")} av {result.previousImport.importedBy}.</>
            )}
            {code === "AccountsAlreadyRegisteredAsServices" && (
            <> Konton: {result.accountsWithServices.join(", ")}.</>
            )}
        </div>
    ))}

    {result.warnings.map((code) => (
        <div key={code} className="alert alert-warning">{warningTexts[code] ?? code}</div>
    ))}

    {/* File information */}
    <ImportDetails title="Filinformation">
        <table className="table table-sm w-auto">
            <tbody>
                <tr><th>Fil</th><td>{result.fileName}</td></tr>
                <tr><th>Företag</th><td>{result.company ?? "–"}</td></tr>
                <tr><th>Period</th><td>{result.periodFrom ?? "?"} – {result.periodTo ?? "?"}</td></tr>
                <tr><th>Konton</th><td>{result.accounts.map((account) => account.number + " " + account.name).join(", ")}</td></tr>
                <tr><th>Preliminär</th><td>{result.isPreliminary ? "Ja" : "Nej"}</td></tr>
                {result.importBatchId && <tr><th>Import-id</th><td>{result.importBatchId}</td></tr>}
            </tbody>
        </table>
    </ImportDetails>

    {/* Detailed import summary */}
    <ImportDetails title="Detaljerad sammanställning">
        <table className="table table-sm">
            <thead>
                <tr>
                    <th></th>
                    <th className="text-end">Rader</th>
                    <th className="text-end">Netto</th>
                </tr>
            </thead>
            <tbody>
                <SummaryRow label={isImported ? "Importerade" : "Importeras"} summary={result.toImport}/>
                <SummaryRow label="Redan importerade (hoppas över)" summary={result.alreadyImported}/>
                <SummaryRow label="Utan leverantör (sparas inte)" summary={result.withoutSupplier}/>
            </tbody>
        </table>
    </ImportDetails>


    {result.issues.length > 0 && (
        <>
        <h3 className="fs-5">Avvikelser i filen</h3>
        <ul>
            {result.issues.map((issue) => (
            <li key={issue.rowNumber + issue.code}>
                Rad {issue.rowNumber}: {issueTexts[issue.code] ?? issue.code}
            </li>
            ))}
        </ul>
        </>
    )}

    {result.newSuppliers.length > 0 && (
        <ImportDetails
            title={isImported ? "Nya leverantörer skapade" : "Nya leverantörer"}
            count={result.newSuppliers.length}
        >
            <ul className="mb-0">
                {result.newSuppliers.map((name) => (
                    <li key={name}>{name}</li>
                ))}
            </ul>
        </ImportDetails>
    )}

    {result.rowsWithoutSupplier.length > 0 && (
        <ImportDetails
            title="Rader utan leverantör"
            count={result.rowsWithoutSupplier.length}
        >
            <table className="table table-sm">
                <thead>
                    <tr>
                        <th>Rad</th>
                        <th>Konto</th>
                        <th>Vernr</th>
                        <th>Datum</th>
                        <th>Text</th>
                        <th className="text-end">Netto</th>
                    </tr>
                </thead>
                <tbody>
                    {result.rowsWithoutSupplier.map((row) => (
                        <tr key={row.rowNumber}>
                            <td>{row.rowNumber}</td>
                            <td>{row.account}</td>
                            <td>{row.voucher}</td>
                            <td>{row.date}</td>
                            <td>{row.text}</td>
                            <td className="text-end">
                                {formatSek(row.netSek)}
                            </td>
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
  summary: { count: number; netSek: number };
};

function SummaryRow({ label, summary }: SummaryRowProps) {
  return (
    <tr>
      <th>{label}</th>
      <td className="text-end">{formatNumber(summary.count)}</td>
      <td className="text-end">{formatSek(summary.netSek)}</td>
    </tr>
  );
}

export default VismaGoodsPreview;