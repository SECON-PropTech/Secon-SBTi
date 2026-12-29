import { useEffect, useState } from "react";
import { Plus } from "lucide-react";
import type { EnergyConsumptionResponse } from "../types/energyConsumption";
//CSS for the page
import "../components/Scope311/EnergyConsumption.css"
//fetching from backend
import { getEnergyConsumption } from "../Services/energyConsumptionService";
import { formatNumber } from "../utils/format";
//components for this page
import YearPicker from "../components/Scope311/YearPicker";
import ProductTable from "../components/Scope311/ProductTable";
import { usePermissions } from "../hooks/usePermissions";
import { useYear } from "../hooks/useYear";

// Scope 3.11: how much energy the products use during their lifetime.
// The page fetches the data and decides what to show. The table handles the rest.
function Scope311() {
  const { can } = usePermissions();
  const canRead = can("ReadSoldProductUsage");
  //the reporting year
  const [year, setYear] = useYear(canRead);

  //The report from the backend
  const [report, setReport] = useState<EnergyConsumptionResponse | null>(null);
  //An error message if the fetch fails. not an error if null
  const [error, setError] = useState<string | null>(null);
  // Counts up every time a product is saved
  const [reloadCount, setReloadCount] = useState(0);

  const [isAdding, setIsAdding] = useState(false);
  
  const canWrite = can("WriteSoldProductUsage");


  //runs when the page opens and again every time the year changes
 useEffect(() => {
  let active = true;

  getEnergyConsumption(year)
    .then((data) => {
      if (!active) return;
      setReport(data);
      setError(null);
    })
    .catch((error: Error) => {
      if (!active) return;
      setReport(null);
      setError(error.message);
    });

  return () => {
    active = false;
  };
}, [year, reloadCount]);
  
  //Throws away the old data when a new year is selected
  // the page shows "Hämtar data .." until the new data comes
  function handleYearChange(newYear: number) {
    setYear(newYear);
    setReport(null);
    setError(null);
    setIsAdding(false)
  }

  // Decide what to show under the heading
  let content;
  if (error !== null) {
    content = <div className="alert alert-danger">{error}</div>;
  } else if (report === null) {
    content = (
      <section className="energy-box">
        <p className="text-secondary mb-0">Hämtar data ..</p>
      </section>
    );
  } else if (report.products.length === 0 && !isAdding) {
    content = (
      <section className="energy-box">
        <p className="text-secondary mb-0">Inga sålda produkter för {year}.</p>
      </section>
    );
  } else {
    content = (
      <section className="energy-box">
        <ProductTable products={report.products} total={report.totalActivityKwh}
        year={year}
        isAdding={isAdding}
        canWrite={canWrite}
        onStopAdding={() => setIsAdding(false)}
        onSaved={() => setReloadCount(reloadCount + 1)}/>
      </section>
    );
  }

  return (
    <div className="energy-page scope311">
      <div className="d-flex justify-content-between align-items-start gap-3">
        <div>
          <h1 className="fs-2 my-1">Energianvändning per produkt</h1>
          <p className="text-secondary mb-0">Livstidsenergi för produkter sålda under valt år.</p>
        </div>
        {canRead && <YearPicker year={year} onChange={handleYearChange}/>}
      </div>

      {/*The total for the year*/}
      {report !== null && (
        <div className="energy-summary">
          <div>
            <p className="small text-secondary mb-1">Beräknad livstidsenergi ({year})</p>
            <p className="energy-summary-total mb-0">{formatNumber(report.totalActivityKwh)} kWh</p>
          </div>

          <button
            type="button"
            className="btn energy-primary-button"
            disabled={isAdding || !canWrite}
            onClick={() => setIsAdding(true)}>
            <Plus size={16}/> Lägg till produkt
          </button>
        </div>
      )}
      {content}
    </div>
  );
}

export default Scope311;
