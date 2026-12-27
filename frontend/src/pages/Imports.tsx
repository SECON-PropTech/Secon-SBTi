import { CalendarDays, FileSpreadsheet, Upload, History, ChevronRight } from "lucide-react";
import "../components/Imports/Import.css"
import type { PageId } from "../types/navigation";

type Props = {
    onSelect: (page: PageId) => void;
};

// Available and upcoming import sources.
const importSources = [
    {
        id: "visma-goods",
        name: "Visma - huvudbok",
        description: "Köpta varor",
        available: true,
    },
    {
        id: "visma-services",
        name: "Visma - resultatrapport",
        description: "Köpta tjänster",
        available: true,
    },
    {
        id: "mobigo",
        name: "Mobigo",
        description: "Sålda produkter",
        available: true,
    },
    {
        id: "okq8",
        name: "OKQ8",
        description: "Drivmedel",
        available: false,
    },
    {
        id: "autoplan",
        name: "Autoplan",
        description: "Drivmedel",
        available: false,
    },
];

function Imports({ onSelect }: Props) {

  const currentMonth = new Date().toLocaleDateString("sv-SE", {
      month: "long",
      year: "numeric",
  });

  return (
    <div className="imports-page">
        {/* Page heading */}
        <div className="mb-4">
            <p className="text-uppercase small text-secondary mb-1">SBTi-rapportering</p>
            <h1 className="fs-2 my-1">Månadsöversikt</h1>
            <p>Hantera månadens importer och följ rapporteringens status.</p>
        </div>

        {/* Current reporting month */}
        <section className="imports-box mb-4">
            <div className="imports-month">
                <div className="imports-icon">
                    <CalendarDays size={24} />
                </div>

                <div>
                    <p className="small text-secondary mb-1">Rapporteringsmånad</p>
                    <h2 className="fs-4 mb-0 imports-month-title">{currentMonth}</h2>
                </div>
            </div>
        </section>

        {/* Import sources */}
        <section className="imports-box mb-4">
            <h2 className="fs-4 mb-3">Importera underlag</h2>

            {importSources.map((source) => (
                <div className="imports-row" key={source.id}>
                    <div className="imports-icon">
                        <FileSpreadsheet size={22} />
                    </div>

                    <div className="imports-source">
                        <h3 className="fs-6 mb-1">{source.name}</h3>
                        <p className="text-secondary small mb-0">{source.description}</p>

                        {!source.available && (
                            <p className="small text-secondary mb-0">Kommer snart</p>
                        )}
                    </div>

                    <button
                        type="button"
                        className="imports-button"
                        disabled={!source.available}
                        onClick={() => {
                            if (source.id === "visma-goods") {
                                onSelect("visma-goods")
                            }
                            if (source.id === "visma-services") {
                                onSelect("visma-services")
                            }
                                if (source.id === "mobigo") {
                                onSelect("mobigo")
                            }
                        }}
                    >
                        <Upload size={16} />
                        Importera
                    </button>
                </div>
            ))}
        </section>

        {/* Import history */}
        <button
            type="button"
            className="imports-box imports-history"
            onClick={() => onSelect("history")}
        >
            <div className="imports-icon"><History size={24} /></div>

            <div className="imports-source">
                <span className="fw-semibold">Tidigare importer</span>
                <p className="small text-secondary mb-0">Visa och hantera importhistorik.</p>
            </div>

            <ChevronRight size={20} />
        </button>
    </div>
  );
}

export default Imports;
