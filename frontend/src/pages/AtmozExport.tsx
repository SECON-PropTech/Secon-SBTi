import { useState } from "react";
import { useNavigate } from "react-router-dom";
import AtmozExportPanel from "../components/Scope31/AtmozExportPanel";
import { guessDecimalSeparator, type DecimalSeparator } from "../utils/excelClipboard";
import { ArrowLeft, Settings2} from "lucide-react";
import "../components/Exports/Export.css";
import { paths } from "../utils/paths";

// Remembers the user's choice in this browser, so it only has to be made once.
const DECIMAL_SEPARATOR_KEY = "atmozExport.decimalSeparator";

function readDecimalSeparator(): DecimalSeparator {
    const saved = localStorage.getItem(DECIMAL_SEPARATOR_KEY);
    return saved === "," || saved === "." ? saved : guessDecimalSeparator();
}

/**
 * Lets the user copy a year's data and paste it into Atmoz' collection file (Insamlingsfil).
 * One Atmoz file covers one calendar year, so the page works per year, not per free period.
 * Each Atmoz tab gets its own section. Only "3.1 Köpta varor" exists so far.
 */
function AtmozExport() {
    const navigate = useNavigate();
    const currentYear = new Date().getFullYear();
    const [year, setYear] = useState(String(currentYear));
    const [decimalSeparator, setDecimalSeparator] = useState<DecimalSeparator>(readDecimalSeparator);

    function changeDecimalSeparator(separator: DecimalSeparator) {
        localStorage.setItem(DECIMAL_SEPARATOR_KEY, separator);
        setDecimalSeparator(separator);
    }

    return (
        <div className="exports-page p-4">
            <div className="exports-header mb-4">
                <div>
                    <h1 className="fs-2 mb-2">Exportera till Atmoz-excel</h1>
                    <p className="text-muted mb-0">Förbered och kopiera data till Atmoz insamlingsfil.</p>
                </div>

                <button type="button" className="exports-back" onClick={() => navigate(paths["exports"])}>
                    <ArrowLeft size={18} />
                    Tillbaka till exporter
                </button>
            </div>

            <div className="exports-box mb-4">
                <div className="exports-section-header">
                    <div className="exports-icon">
                        <Settings2 size={22} />
                    </div>
                    <h2 className="fs-5 mb-0">Exportinställningar</h2>
                </div>

                <div className="exports-settings">
                    <div>
                        <label htmlFor="atmoz-year" className="form-label fw-medium">Rapporteringsår</label>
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

                <fieldset className="mb-0">
                    <legend className="form-label fs-6 fw-medium">
                        Decimaltecken i din Excel
                    </legend>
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
            </div>
        </div>

            {/* The key starts the section fresh, so a "copied" message never belongs to another year or format. */}
            <AtmozExportPanel key={`${year}-${decimalSeparator}`} year={year} decimalSeparator={decimalSeparator} />
        </div>
    );
}

export default AtmozExport;
