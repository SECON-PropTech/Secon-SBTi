import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import type { ImportBatch, ImportBatchesOutcome } from "../../types/importBatch";
import { getImportBatches, revertImportBatch } from "../../Services/importBatchService";
import { formatNumber } from "../../utils/format";
import { ArrowLeft, Undo2, History } from "lucide-react";
import "./Import.css";
import { paths } from "../../utils/paths";

// The values of import_batch.source in the database.
const sourceLabels: Record<string, string> = {
  visma_4010: "Visma - köpta varor",
  visma_services: "Visma - köpta tjänster",
  mobigo: "Mobigo - sålda produkter",
  okq8: "OKQ8 - drivmedel",
  autoplan: "Autoplan - drivmedel",
};

type RevertMessage = {
  kind: "success" | "error";
  text: string;
};

function formatFiles(batch: ImportBatch): string {
  return batch.fileNames.length > 0 ? batch.fileNames.join(", ") : "–";
}

function ImportHistory() {
  const navigate = useNavigate();
  const [list, setList] = useState<ImportBatchesOutcome | null>(null);
  const [revertMessage, setRevertMessage] = useState<RevertMessage | null>(null);
  const [isWorking, setIsWorking] = useState(false);

  useEffect(() => {
    getImportBatches().then(setList);
  }, []);

  async function handleRevert(batch: ImportBatch) {
    const confirmed = window.confirm(
      `Ångra importen av ${formatFiles(batch)}?\n` +
      `${formatNumber(batch.rowCount)} rader från importen tas bort. `
    );

    if (!confirmed) return;

    setIsWorking(true);
    setRevertMessage(null);

    const result = await revertImportBatch(batch.id);
    setRevertMessage(result.kind === "ok"
      ? { kind: "success", text: `Importen av ${formatFiles(batch)} är ångrad.` }
      : { kind: "error", text: result.message });

    // Also after an error, since someone else may have reverted the import already.
    setList(await getImportBatches());
    setIsWorking(false);
  }
  return (

  <div className="imports-page p-4">
      <button type="button" className="imports-back mb-3" onClick={() => navigate(paths["imports"])} disabled={isWorking}>
          <ArrowLeft size={18} />
          Tillbaka till importer
      </button>

      <h1 className="fs-2 mb-2">Tidigare importer</h1>

      <p className="text-muted mb-4">Här kan du se och hantera tidigare genomförda importer.</p>

      {revertMessage !== null && (
        <div className={revertMessage.kind === "success" ? "alert alert-success" : "alert alert-danger"}>
          {revertMessage.text}
        </div>
      )}

      {list === null && <p>Hämtar importer ..</p>}

      {list?.kind === "error" && <div className="alert alert-danger">{list.message}</div>}

      {list?.kind === "ok" && list.data.length === 0 && (
        <div className="imports-box imports-empty">
            <div className="imports-icon">
                <History size={24} />
            </div>
            
            <h2 className="fs-5 mb-0">Inga tidigare importer</h2>
            <p className="text-muted mb-0">När du genomför en import kommer den att visas här.</p>
        </div>
    )}

      {list?.kind === "ok" && list.data.length > 0 && (
        <div className="imports-box">
            <div className="imports-history-table">
                <table className="table">
                  <thead>
                    <tr>
                      <th>Importerad</th>
                      <th>Källa / fil</th>
                      <th>Importerad av</th>
                      <th className="text-end">Rader</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {list.data.map((batch) => (
                      <tr key={batch.id}>
                        <td>
                            <div>
                                {new Date(batch.importedAt).toLocaleDateString("sv-SE")}
                            </div>
                            <div className="text-muted small">
                                {new Date(batch.importedAt).toLocaleTimeString("sv-SE")}
                            </div>
                        </td>
                        <td>
                            <div className="fw-medium">
                                {sourceLabels[batch.source] ?? batch.source}
                            </div>
                            <div className="text-muted small">
                                {formatFiles(batch)}
                            </div>
                        </td>
                        <td>{batch.importedBy}</td>
                        <td className="text-end">{formatNumber(batch.rowCount)}</td>
                        <td>
                          <button
                            type="button"
                            className="btn btn-outline-danger imports-revert-button"
                            onClick={() => handleRevert(batch)}
                            disabled={isWorking || !batch.canRevert}
                            title={batch.canRevert ? undefined : "Ångra först den senare importen från Mobigo."}
                          >
                            <Undo2 size={16} />
                            Ångra
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
            </div>
        </div>
    )}
    </div>
  );
}

export default ImportHistory;
