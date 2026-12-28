import { useState } from "react";
import { useNavigate } from "react-router-dom";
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

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    setFile(event.target.files?.[0] ?? null);
    setOutcome(null);
    setIsImported(false);
  }

  async function handlePreview() {
    if (file === null) return;

    setIsWorking(true);
    setOutcome(await previewVismaServices(file));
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
    <div>
      <button type="button" className="btn btn-link px-0" onClick={() => navigate(paths["imports"])} disabled={isWorking}>
        Tillbaka till importer
      </button>

      <h1>Import från Visma, resultatrapport</h1>
      <p>
        Välj en resultatrapport för hela företaget, exporterad från Visma som Excel-fil (.xlsx eller .xls, max 10 MB).
        Konton som är kopplade till en tjänstekategori på sidan Tjänstekonton sparas som köpta tjänster i scope 3.1.
      </p>
      <p>
        Rapporten kan gälla ett helt år, ett kvartal eller en månad, men perioderna får inte överlappa varandra.
        Beloppen syns i en månadsrapport bara om resultatrapporten gäller en enda månad.
      </p>

      <div className="mb-3">
        <label className="form-label" htmlFor="visma-services-file">Resultatrapport</label>
        <input
          id="visma-services-file"
          type="file"
          className="form-control"
          accept=".xlsx,.xls"
          onChange={handleFileChange}
          disabled={isWorking}
        />
      </div>

      <button
        type="button"
        className="btn btn-secondary me-2"
        onClick={handlePreview}
        disabled={file === null || isWorking || isImported}
      >
        Förhandsgranska
      </button>
      <button type="button" className="btn btn-primary" onClick={handleImport} disabled={!canImport}>
        Importera
      </button>

      <div className="mt-3">
        {isWorking && <p role="status">Läser filen ..</p>}

        {outcome?.kind === "error" && <div className="alert alert-danger" role="alert">{outcome.message}</div>}

        {outcome?.kind === "blocked" && (
          <div className="alert alert-danger" role="alert">Importen stoppades. Inget har sparats.</div>
        )}

        {isImported && <div className="alert alert-success" role="status">Importen är sparad.</div>}

        {outcome !== null && outcome.kind !== "error" && (
          <VismaServicesPreview result={outcome.data} isImported={isImported} />
        )}
      </div>
    </div>
  );
}

export default ImportVismaServices;
