import { useState, useRef } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Upload, FileSpreadsheet, Trash2 } from "lucide-react";
import type { ChangeEvent } from "react";
import type { MobigoImportOutcome } from "../../../types/mobigoImport";
import { importMobigo, previewMobigo } from "../../../Services/mobigoImportService";
import MobigoPreview from "./MobigoPreview";
import { paths } from "../../../utils/paths";


function ImportMobigo() {
  const navigate = useNavigate();
  const [file, setFile] = useState<File | null>(null);
  const [outcome, setOutcome] = useState<MobigoImportOutcome | null>(null);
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
    setOutcome(await previewMobigo(file));
    setIsImported(false);
    setIsWorking(false);
  }

  async function handleImport() {
    if (file === null) return;

    setIsWorking(true);
    const result = await importMobigo(file);
    setOutcome(result);
    setIsImported(result.kind === "ok");
    setIsWorking(false);
  }

  const canImport = !isWorking && !isImported && outcome?.kind === "ok" && outcome.data.canImport;

 return (
    <div className="imports-page">
        <div className="mb-4">
            <div className="imports-header">
                <h1 className="fs-2 my-1">Import från Mobigo</h1>

                <button type="button" className="imports-back" onClick={() => navigate(paths["imports"])} disabled={isWorking}>
                    <ArrowLeft size={18} />
                    Tillbaka till startsidan
                </button>
            </div>

            <p>
                Välj en lista med uppdragsrader exporterad från Mobigo som Excel-fil (.xlsx eller .xls, max 10 MB).
                Rader med artikelnummer från klara uppdrag sparas som sålda produkter i scope 3.11 och 3.12.
                Rader som redan är importerade från en annan fil hoppas över.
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

      {outcome?.kind === "error" && <div className="alert alert-danger">{outcome.message}</div>}

      {outcome?.kind === "blocked" && (
        <div className="alert alert-danger">Importen stoppades. Inget har sparats.</div>
      )}

      {isImported && <div className="alert alert-success">Importen är sparad.</div>}

      {outcome !== null && outcome.kind !== "error" && (
          <MobigoPreview result={outcome.data} isImported={isImported}
          />
      )}
    </div>
  );
}

export default ImportMobigo;
