import { useState } from "react";
import AtmozExportPanel from "../components/Scope31/AtmozExportPanel";
import { guessDecimalSeparator, type DecimalSeparator } from "../utils/excelClipboard";

// Remembers the user's choice in this browser, so it only has to be made once.
const DECIMAL_SEPARATOR_KEY = "atmozExport.decimalSeparator";

function readDecimalSeparator(): DecimalSeparator {
    const saved = localStorage.getItem(DECIMAL_SEPARATOR_KEY);
    return saved === "," || saved === "." ? saved : guessDecimalSeparator();
}

type Props = {
    initialYear: string;
    onBack: () => void;
};

/**
 * Lets the user copy a year's data and paste it into Atmoz' collection file (Insamlingsfil).
 * One Atmoz file covers one calendar year, so the page works per year, not per free period.
 * Each Atmoz tab gets its own section. Only "3.1 Köpta varor" exists so far.
 */
function AtmozExport({ initialYear, onBack }: Props) {
    const [year, setYear] = useState(initialYear);
    const [decimalSeparator, setDecimalSeparator] = useState<DecimalSeparator>(readDecimalSeparator);
    const currentYear = new Date().getFullYear();

    function changeDecimalSeparator(separator: DecimalSeparator) {
        localStorage.setItem(DECIMAL_SEPARATOR_KEY, separator);
        setDecimalSeparator(separator);
    }

    return (
        <div>
            <button type="button" className="btn btn-link px-0 mb-2" onClick={onBack}>
                ← Tillbaka
            </button>

            <h1>Exportera till Atmoz-excel</h1>

            <div className="mb-3">
                <label htmlFor="atmoz-year" className="form-label">Rapporteringsår</label>
                <select
                    id="atmoz-year"
                    className="form-select w-auto"
                    value={year}
                    onChange={(event) => setYear(event.target.value)}
                >
                    {Array.from({ length: currentYear - 2019 }, (_, index) => currentYear - index).map((listYear) => (
                        <option key={listYear} value={listYear}>{listYear}</option>
                    ))}
                </select>
            </div>

            <fieldset className="mb-4">
                <legend className="form-label fs-6">Decimaltecken i din Excel</legend>
                <div className="form-check form-check-inline">
                    <input
                        className="form-check-input"
                        type="radio"
                        name="decimal-separator"
                        id="decimal-comma"
                        checked={decimalSeparator === ","}
                        onChange={() => changeDecimalSeparator(",")}
                    />
                    <label className="form-check-label" htmlFor="decimal-comma">Komma (1234,5)</label>
                </div>
                <div className="form-check form-check-inline">
                    <input
                        className="form-check-input"
                        type="radio"
                        name="decimal-separator"
                        id="decimal-dot"
                        checked={decimalSeparator === "."}
                        onChange={() => changeDecimalSeparator(".")}
                    />
                    <label className="form-check-label" htmlFor="decimal-dot">Punkt (1234.5)</label>
                </div>
                <div className="form-text">Byt om Excel inte läser beloppen som tal.</div>
            </fieldset>

            {/* The key starts the section fresh, so a "copied" message never belongs to another year or format. */}
            <AtmozExportPanel key={`${year}-${decimalSeparator}`} year={year} decimalSeparator={decimalSeparator} />
        </div>
    );
}

export default AtmozExport;
