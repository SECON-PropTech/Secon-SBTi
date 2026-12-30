import { useState } from "react";
import { ChevronRight, TriangleAlert } from "lucide-react";
import type { Vehicle, VehicleUsage } from "../../types/vehicle";
import { formatNumber } from "../../utils/format";
import { totalPerUnit } from "../../utils/vehicleUsage";
import FuelRows from "./FuelRows";

type Props = {
    vehicle: Vehicle;
    //null until the fuel is fetched, so a failed fetch doesn't look like missing fuel
    rows: VehicleUsage[] | null;
    fetchText: string;
    year: number;
};

// One vehicle with its fuel for the year. Opens to show the rows behind the totals.
function VehicleRow({ vehicle, rows, fetchText, year }: Props) {
    const [isOpen, setIsOpen] = useState(false);
    const totals = totalPerUnit(rows ?? []);

    let fuelCells;
    if (rows === null) {
        fuelCells = <td colSpan={3} className="text-secondary">{fetchText}</td>;
    } else if (totals.length === 0) {
        fuelCells = (
            <td colSpan={3} className="energy-missing-text">
                <TriangleAlert size={16} className="me-1" aria-hidden="true"/>
                Saknar uppgift för {year}
            </td>
        );
    } else {
        //one line per unit in each cell. nowrap keeps the lines level with each other
        fuelCells = (
            <>
                <td className="text-nowrap">{totals.map((unit) => <div key={unit.unit}>{unit.fuels.join(", ")}</div>)}</td>
                <td className="text-nowrap text-end fw-semibold">
                    {totals.map((unit) => <div key={unit.unit}>{formatNumber(unit.total)} {unit.unit}</div>)}
                </td>
                <td className="text-nowrap">{totals.map((unit) => <div key={unit.unit}>{unit.sources.join(", ")}</div>)}</td>
            </>
        );
    }

    return (
        <>
            <tr className={isOpen ? "energy-row energy-row-open" : "energy-row"} onClick={() => setIsOpen(!isOpen)}>
                <td className="energy-chevron-cell">
                    {/* No onClick of its own, a click on the button reaches the row */}
                    <button type="button" className="btn btn-sm energy-edit-button" aria-expanded={isOpen}
                        aria-label={`Visa drivmedel för ${vehicle.registrationNumber}`}>
                        <ChevronRight size={18} className="energy-chevron" aria-hidden="true"/>
                    </button>
                </td>
                <td className="fw-semibold">{vehicle.registrationNumber}</td>
                <td>{vehicle.vehicleType ?? "–"}</td>
                {fuelCells}
            </tr>

            {isOpen && (
                <tr className="energy-details-row">
                    <td></td>
                    <td colSpan={5}>
                        {rows === null ? fetchText : <FuelRows rows={rows} year={year}/>}
                    </td>
                </tr>
            )}
        </>
    );
}

export default VehicleRow;
