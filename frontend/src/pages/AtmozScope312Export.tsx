import { useState } from "react";
import { useNavigate } from "react-router-dom";
import AtmozScope312ExportPanel from "../components/Scope312/AtmozScope312ExportPanel";
import { guessDecimalSeparator, type DecimalSeparator } from "../utils/excelClipboard";
import { ArrowLeft, Settings2 } from "lucide-react";
import "../components/Exports/Export.css";
import { paths } from "../utils/paths";

// Remembers the user's choice in this browser.
const DECIMAL_SEPARATOR_KEY = "atmozExport.decimalSeparator";

function readDecimalSeparator(): DecimalSeparator {
    const saved = localStorage.getItem(DECIMAL_SEPARATOR_KEY);
    return saved === "," || saved === "." ? saved : guessDecimalSeparator();
}

function AtmozScope312Export() {
    const navigate = useNavigate();
    const currentYear = new Date().getFullYear();
    const [year, setYear] = useState(currentYear);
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
                        <label htmlFor="scope312-year" className="form-label fw-medium">Rapporteringsår</label>

                        <select
                            id="scope312-year"
                            className="form-select w-auto"
                            value={year}
                            onChange={(event) => setYear(Number(event.target.value))}
                        >   {/* -2019 to make the year start on 2020 */}
                            {Array.from({ length: currentYear - 2019 },(_, index) => currentYear - index).map((listYear) => (
                                <option key={listYear} value={listYear}>{listYear}</option>
                            ))}
                        </select>
                    </div>

                    <fieldset className="mb-0">
                        <legend className="form-label fs-6 fw-medium">Decimaltecken i din Excel</legend>

                        <div className="form-check form-check-inline">
                            <input
                                className="form-check-input"
                                type="radio"
                                name="scope312-decimal"
                                id="scope312-decimal-comma"
                                checked={decimalSeparator === ","}
                                onChange={() => changeDecimalSeparator(",")}
                            />
                            <label className="form-check-label" htmlFor="scope312-decimal-comma">Komma (1234,5)</label>
                        </div>

                        <div className="form-check form-check-inline">
                            <input
                                className="form-check-input"
                                type="radio"
                                name="scope312-decimal"
                                id="scope312-decimal-dot"
                                checked={decimalSeparator === "."}
                                onChange={() => changeDecimalSeparator(".")}
                            />
                            <label className="form-check-label" htmlFor="scope312-decimal-dot">Punkt (1234.5)</label>
                        </div>

                        <div className="form-text">
                            Byt om Excel inte läser beloppen som tal.
                        </div>
                    </fieldset>
                </div>
            </div>

            <AtmozScope312ExportPanel key={`${year}-${decimalSeparator}`} year={year} decimalSeparator={decimalSeparator}/>
        </div>
    );
}

export default AtmozScope312Export;