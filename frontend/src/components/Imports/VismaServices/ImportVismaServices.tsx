import { useNavigate } from "react-router-dom";
import { useState, useRef } from "react";
import { ArrowLeft, Upload, FileSpreadsheet, Trash2 } from "lucide-react";
import type { ChangeEvent } from "react";
import type { VismaServicesImportOutcome } from "../../../types/vismaServicesImport";
import { importVismaServices, previewVismaServices } from "../../../Services/vismaServicesImportService";
import VismaServicesPreview from "./VismaServicesPreview";
import { paths } from "../../../utils/paths";

function ImportVismaServices() {
  const navigate = useNavigate();
  const [file, setFile] = useState<File | null>(null);
  const [outcome, setOutcome] = useState<VismaServicesImportOutcome | null>(null);
  const [isImported, setIsImported] = useState(false);
  const [isWorking, setIsWorking] = useState(false);
  const fileInputRef = useRef<HTMLInputElement>(null);

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    setFile(event.target.files?.[0] ?? null);
    setOutcome(null);
    setIsImported(false);
  }

  // Clear the selected file and previous import results.
  function handleRemoveFile() {
    setFile(null);
    setOutcome(null);
    setIsImported(false);

    if (fileInputRef.current) {
      fileInputRef.current.value = "";
    }
  }

  async function handlePreview() {
    if (file === null) return;

    setIsWorking(true);
    setOutcome(await previewVismaServices(file));
    setIsImported(false);
    setIsWorking(false);
  }

  async function handleImport() {
    if (file === null) return;

    setIsWorking(true);
    const result = await importVismaServices(file);
    setOutcome(result);
    setIsImported(result.kind === "ok");
    setIsWorking(false);
  }

  const canImport = !isWorking && !isImported && outcome?.kind === "ok" && outcome.data.canImport;

  return (
    <div className="imports-page">
      <div className="mb-4">
        <div className="imports-header">
          <h1 className="fs-2 my-1">Import från Visma, resultatrapport</h1>

          <button type="button" className="imports-back" onClick={() => navigate(paths["imports"])} disabled={isWorking}>
            <ArrowLeft size={18} />
            Tillbaka till startsidan
          </button>
        </div>

        <p>
          Välj en resultatrapport för hela företaget, exporterad från Visma som Excel-fil (.xlsx eller .xls, max 10 MB).
          Konton som är kopplade till en tjänstekategori på sidan Tjänstekonton sparas som köpta tjänster i scope 3.1.
        </p>

        <p>
          Rapporten kan gälla ett helt år, ett kvartal eller en månad, men perioderna får inte överlappa varandra.
          Beloppen syns i en månadsrapport bara om resultatrapporten gäller en enda månad.
        </p>
      </div>

      {/* File upload */}
      <div className="imports-box mb-4">
        <h2 className="fs-4 mb-3">Ladda upp underlag</h2>

        <input ref={fileInputRef} type="file" accept=".xlsx,.xls" onChange={handleFileChange} disabled={isWorking} hidden/>

        {file === null ? (
          <button type="button" className="imports-upload" onClick={() => fileInputRef.current?.click()} disabled={isWorking}>
            <Upload size={32} />
            <span className="fw-semibold">Klicka för att välja en fil</span>
            <span className="small text-secondary">Excel (.xlsx eller .xls) · Max 10 MB</span>
          </button>
        ) : (
          <div className="imports-selected-file">
            <div className="imports-icon">
              <FileSpreadsheet size={24} />
            </div>

            <div className="imports-source">
              <p className="fw-semibold mb-1">{file.name}</p>
              <p className="small text-secondary mb-0">{(file.size / 1024).toFixed(1)} KB</p>
            </div>

            <button type="button" className="imports-outline-button" onClick={handleRemoveFile} disabled={isWorking}>
              <Trash2 size={16} />
              Ta bort
            </button>
          </div>
        )}

        {/* Import actions */}
        <div className="imports-actions">
          <button type="button" className="imports-outline-button" onClick={() => navigate(paths["imports"])} disabled={isWorking}>
            {isImported ? "Tillbaka" : "Avbryt"}
          </button>

          <div className="imports-action-buttons">
            <button type="button" className="imports-button" onClick={handlePreview} disabled={file === null || isWorking || isImported}>
              Förhandsgranska
            </button>

            <button type="button" className="imports-button" onClick={handleImport} disabled={!canImport}>
              Importera
            </button>
          </div>
        </div>
      </div>

      {isWorking && <p role="status">Läser filen ..</p>}

      {outcome?.kind === "error" && (
        <div className="alert alert-danger" role="alert">
          {outcome.message}
        </div>
      )}

      {outcome?.kind === "blocked" && (
        <div className="alert alert-danger" role="alert">
          Importen stoppades. Inget har sparats.
        </div>
      )}

      {isImported && (
        <div className="alert alert-success" role="status">
          Importen är sparad.
        </div>
      )}

      {outcome !== null && outcome.kind !== "error" && (
        <VismaServicesPreview result={outcome.data} isImported={isImported}/>
      )}
    </div>
  );
}

export default ImportVismaServices;
