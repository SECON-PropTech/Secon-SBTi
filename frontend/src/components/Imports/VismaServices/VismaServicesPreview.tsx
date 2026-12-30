import type { VismaServicesConflict, VismaServicesImportResponse } from "../../../types/vismaServicesImport";
import { formatNumber } from "../../../utils/format";
import ImportSummary from "../shared/ImportSummary";
import ImportDetails from "../shared/ImportDetails";

const blockerTexts: Record<string, string> = {
  FileAlreadyImported: "Filen har redan importerats.",
  ReconciliationFailed: "Summorna i filen stämmer inte, se avvikelserna nedan.",
  PartialCompany: "Rapporten gäller inte hela företaget. Exportera den för resultatenheten Hela företaget.",
  PeriodSpansYears: "Rapportens period går över ett årsskifte. Exportera en rapport per kalenderår.",
  AccountsAlreadyRegistered:
    "Några av kontona har redan kostnader registrerade för samma tid, så de skulle räknas dubbelt. Se listan nedan.",
  NothingToImport:
    "Inget konto med belopp i filen är kopplat till en tjänstekategori. Koppla kontona på sidan Tjänstekonton först.",
};

const warningTexts: Record<string, string> = {
  PreliminaryReport:
    "Rapporten är preliminär. Om belopp ändras i Visma efteråt behöver importen ångras och en ny rapport importeras.",
  PeriodNotEnded:
    "Rapporten skrevs ut innan perioden var slut, så kostnader kan saknas. " +
    "En ny rapport för samma period kan bara importeras om den här importen först ångras.",
};

const issueTexts: Record<string, string> = {
  SubtotalMismatch: "Summeringsraden stämmer inte med kontona ovanför",
  SubtotalWithoutHeading: "Summeringsraden hör inte till någon rubrik",
  HeadingWithoutSubtotal: "Rubriken saknar summeringsrad",
  ResultLineMismatch: "Resultatraden stämmer inte med kontona ovanför",
  DuplicateAccount: "Kontot finns redan längre upp i rapporten",
  UnknownRow: "Raden kunde inte tolkas",
};

function formatSek(amount: number): string {
  return amount.toLocaleString("sv-SE", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " kr";
}

function conflictSource(conflict: VismaServicesConflict): string {
  if (conflict.type === "good") {
    return conflict.isImported ? "Köpta varor, importerade från huvudbok" : "Köpta varor, registrerade för hand";
  }

  return conflict.isImported ? "Köpt tjänst, importerad från resultatrapport" : "Köpt tjänst, registrerad för hand";
}

type Props = {
  result: VismaServicesImportResponse;
  isImported: boolean;
};

function VismaServicesPreview({ result, isImported }: Props) {
  return (
    <div className="imports-box mb-4">
      <h2 className="fs-4 mb-4">{isImported ? "Importresultat" : "Förhandsgranskning"}</h2>

      {/* Import summary */}
      <ImportSummary
        items={[
          {
            label: isImported ? "Importerade konton" : "Konton att importera",
            value: formatNumber(result.accounts.length),
          },
          {
            label: isImported ? "Importerat belopp" : "Belopp att importera",
            value: formatSek(result.totalSek),
          },
          {
            label: "Konton utan tjänstekategori",
            value: formatNumber(result.unmappedAccounts.length),
          },
          {
            label: "Redan registrerade kostnader",
            value: formatNumber(result.conflicts.length),
          },
        ]}
      />

      {/* Blockers and warnings */}
      {result.blockers.map((code) => (
        <div key={code} className="alert alert-danger">
          {blockerTexts[code] ?? code}
          {code === "FileAlreadyImported" && result.previousImport && (
            <> Importerad {new Date(result.previousImport.importedAt).toLocaleString("sv-SE")} av {result.previousImport.importedBy}.</>
          )}
        </div>
      ))}

      {result.warnings.map((code) => (
        <div key={code} className="alert alert-warning">
          {warningTexts[code] ?? code}
        </div>
      ))}

      {/* File information */}
      <ImportDetails title="Filinformation">
        <table className="table table-sm w-auto">
          <tbody>
            <tr>
              <th scope="row">Fil</th>
              <td>{result.fileName}</td>
            </tr>
            <tr>
              <th scope="row">Företag</th>
              <td>{result.company ?? "–"}</td>
            </tr>
            <tr>
              <th scope="row">Resultatenhet</th>
              <td>{result.resultUnit ?? "–"}</td>
            </tr>
            <tr>
              <th scope="row">Period</th>
              <td>{result.periodFrom} – {result.periodTo}</td>
            </tr>
            <tr>
              <th scope="row">Preliminär</th>
              <td>{result.isPreliminary ? "Ja" : "Nej"}</td>
            </tr>
          </tbody>
        </table>
      </ImportDetails>

      {/* Issues in the file */}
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

      {/* Previously registered costs */}
      {result.conflicts.length > 0 && (
        <ImportDetails title="Redan registrerade kostnader" count={result.conflicts.length}>
          <p>
            Ångra den tidigare importen under Tidigare importer. Är kostnaden registrerad för hand, ändra beloppet
            till 0 i Scope 3.1.
          </p>

          <table className="table table-sm">
            <thead>
              <tr>
                <th scope="col">Konto</th>
                <th scope="col">Registrerat som</th>
                <th scope="col">Period</th>
              </tr>
            </thead>
            <tbody>
              {result.conflicts.map((conflict, index) => (
                <tr key={index}>
                  <td>{conflict.accountNo}</td>
                  <td>{conflictSource(conflict)}</td>
                  <td>{conflict.periodFrom} – {conflict.periodTo}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </ImportDetails>
      )}

      {/* Purchased services */}
      {result.accounts.length > 0 && (
        <ImportDetails title="Köpta tjänster" count={result.accounts.length}>
          <table className="table table-sm">
            <thead>
              <tr>
                <th scope="col">Konto</th>
                <th scope="col">Namn</th>
                <th scope="col">Tjänstekategori</th>
                <th scope="col" className="text-end">Belopp</th>
              </tr>
            </thead>
            <tbody>
              {result.accounts.map((account) => (
                <tr key={account.accountNo}>
                  <td>{account.accountNo}</td>
                  <td>{account.name}</td>
                  <td>{account.serviceCategoryName}</td>
                  <td className="text-end">
                    {formatSek(account.amountSek)}
                  </td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr>
                <th scope="row" colSpan={3}>Summa ({result.accounts.length} konton)</th>
                <th className="text-end">{formatSek(result.totalSek)}</th>
              </tr>
            </tfoot>
          </table>
        </ImportDetails>
      )}

      {/* Accounts without a service category */}
      {result.unmappedAccounts.length > 0 && (
        <ImportDetails title="Konton utan tjänstekategori" count={result.unmappedAccounts.length}>
          <p>
            De här kostnadskontona sparas inte. Är något av dem en köpt tjänst, koppla det på sidan Tjänstekonton
            {isImported ? ", ångra importen och importera filen igen." : " och förhandsgranska filen igen."}
          </p>

          <table className="table table-sm">
            <thead>
              <tr>
                <th scope="col">Konto</th>
                <th scope="col">Namn</th>
                <th scope="col" className="text-end">Belopp</th>
              </tr>
            </thead>
            <tbody>
              {result.unmappedAccounts.map((account) => (
                <tr key={account.accountNo}>
                  <td>{account.accountNo}</td>
                  <td>{account.name}</td>
                  <td className="text-end">
                    {formatSek(account.amountSek)}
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

export default VismaServicesPreview;
