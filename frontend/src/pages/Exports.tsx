import type { PageId } from "../types/navigation";
import { FileSpreadsheet, Download } from "lucide-react";
import "../components/Exports/Export.css";

type Props = {
    onSelect: (page: PageId) => void;
};

/** Hub that opens the page for each export. */
function Exports({ onSelect }: Props) {
    return (
        <div className="exports-page p-4">
            <h1 className="fs-2 mb-2">Exporter</h1>
            <p className="text-muted mb-4">Exportera data för vidare rapportering i Atmoz.</p>

            <div className="exports-box">
                <h2 className="fs-5 mb-3">Tillgängliga exporter</h2>
                
                <div className="exports-row">
                    <div className="exports-icon">
                        <FileSpreadsheet size={22} />
                    </div>

                    <div className="exports-source">
                        <div className="fw-medium">3.1 Köpta varor</div>
                        <div className="text-muted small">
                            Exportera till Atmoz-excel
                        </div>
                    </div>

                    <button type="button" className="exports-button" onClick={() => onSelect("atmoz-export")}>
                        <Download size={16} />
                        Exportera
                    </button>
                </div>

                <div className="exports-row">
                    <div className="exports-icon">
                        <FileSpreadsheet size={22} />
                    </div>

                    <div className="exports-source">
                        <div className="fw-medium">3.1 Köpta tjänster</div>
                        <div className="text-muted small">Kommer snart</div>
                    </div>

                    <button type="button" className="exports-button" disabled>
                        <Download size={16} />
                        Exportera
                    </button>
                </div>

                <div className="exports-row">
                    <div className="exports-icon">
                        <FileSpreadsheet size={22} />
                    </div>

                    <div className="exports-source">
                        <div className="fw-medium">
                            3.11 Användning av sålda produkter
                        </div>
                        <div className="text-muted small">
                            Exportera till Atmoz-excel
                        </div>
                    </div>

                    <button type="button" className="exports-button" onClick={() => onSelect("atmoz-scope311-export")}>
                        <Download size={16} />
                        Exportera
                    </button>
                </div>

                <div className="exports-row">
                    <div className="exports-icon">
                        <FileSpreadsheet size={22} />
                    </div>

                    <div className="exports-source">
                        <div className="fw-medium">
                            3.12 Slutbehandling av sålda produkter
                        </div>
                        <div className="text-muted small">
                            Exportera till Atmoz-excel
                        </div>
                    </div>

                    <button type="button" className="exports-button" onClick={() => onSelect("atmoz-scope312-export")}>
                        <Download size={16} />
                        Exportera
                    </button>
                </div>
            </div>
        </div>
    );
}

export default Exports;
