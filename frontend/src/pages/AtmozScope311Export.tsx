import { useState } from "react";
import { ArrowLeft, Settings2 } from "lucide-react";

import AtmozScope311ExportPanel from "../components/Scope311/AtmozScope311ExportPanel";

import { guessDecimalSeparator, type DecimalSeparator, } from "../utils/excelClipboard";

import "../components/Exports/Export.css";

const DECIMAL_SEPARATOR_KEY = "atmozExport.decimalSeparator";

type Props = {
    onBack: () => void;
};

export default function AtmozScope311Export({ onBack }: Props) {
    const currentYear = new Date().getFullYear();

    const [year, setYear] = useState(currentYear);

    const [decimalSeparator, setDecimalSeparator] =
        useState<DecimalSeparator>(() => {
            const saved = localStorage.getItem(DECIMAL_SEPARATOR_KEY);

            return saved === "," || saved === "."
                ? saved
                : guessDecimalSeparator();
        });

    const years = Array.from(
        { length: currentYear - 2020 + 1 },
        (_, index) => currentYear - index
    );

    function handleDecimalSeparatorChange(value: DecimalSeparator) {
        setDecimalSeparator(value);
        localStorage.setItem(DECIMAL_SEPARATOR_KEY, value);
    }

    return (
        <div className="exports-page p-4">
            <div className="exports-header mb-4">
                <div>
                    <h1>Exportera till Atmoz-excel</h1>
                    <p>Förbered och kopiera data till Atmoz insamlingsfil.</p>
                </div>

                <button type="button" className="exports-back" onClick={onBack}>
                    <ArrowLeft size={18} />
                    Tillbaka till exporter
                </button>
            </div>

            <section className="exports-box mb-4">
                <div className="exports-section-header">
                    <Settings2 size={22} />
                    <h2>Exportinställningar</h2>
                </div>

                <div className="exports-settings">
                    <div>
                        <label htmlFor="scope311-year" className="form-label">Rapporteringsår</label>

                        <select
                            id="scope311-year"
                            className="form-select"
                            value={year}
                            onChange={(event) => setYear(Number(event.target.value))}
                        >
                            {years.map((option) => (
                                <option key={option} value={option}>
                                    {option}
                                </option>
                            ))}
                        </select>
                    </div>

                    <fieldset>
                        <legend className="form-label">Sifferformatering</legend>

                        <div className="form-check">
                            <input
                                type="radio"
                                className="form-check-input"
                                id="scope311-decimal-comma"
                                name="scope311-decimal"
                                checked={decimalSeparator === ","}
                                onChange={() => handleDecimalSeparatorChange(",")}
                            />

                            <label className="form-check-label" htmlFor="scope311-decimal-comma">Kommatecken (1,5)</label>
                        </div>

                        <div className="form-check">
                            <input
                                type="radio"
                                className="form-check-input"
                                id="scope311-decimal-dot"
                                name="scope311-decimal"
                                checked={decimalSeparator === "."}
                                onChange={() => handleDecimalSeparatorChange(".")}
                            />

                            <label className="form-check-label" htmlFor="scope311-decimal-dot">Punkt (1.5)</label>
                        </div>
                    </fieldset>
                </div>
            </section>

            <AtmozScope311ExportPanel key={`${year}-${decimalSeparator}`} year={year} decimalSeparator={decimalSeparator}/>
        </div>
    );
}