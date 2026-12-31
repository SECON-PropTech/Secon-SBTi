import { useState } from "react";
import { ChevronRight, TriangleAlert } from "lucide-react";
import type { Vehicle, VehicleUsage } from "../../types/vehicle";
import { updateVehicleType } from "../../Services/vehicleService";
import { formatNumber } from "../../utils/format";
import { vehicleTypes } from "../../utils/newVehicleDraft";
import { NO_EDIT_MESSAGE } from "../../utils/noPermission";
import { totalPerUnit } from "../../utils/vehicleUsage";
import Tooltip from "../Scope311/Tooltip";
import FuelRows from "./FuelRows";

type Props = {
    vehicle: Vehicle;
    //null until the fuel is fetched, so a failed fetch doesn't look like missing fuel
    rows: VehicleUsage[] | null;
    fetchText: string;
    year: number;
    canWrite: boolean;
    onTypeSaved: (vehicleType: string | null) => void;
    onFuelChanged: () => void;
};

// One vehicle with its fuel for the year. Opens to show the rows behind the totals.
function VehicleRow({ vehicle, rows, fetchText, year, canWrite, onTypeSaved, onFuelChanged }: Props) {
    const [isOpen, setIsOpen] = useState(false);
    //the details are built the first time the row is opened, since many hidden rows make the page slow
    const [wasOpened, setWasOpened] = useState(false);
    const [isSavingType, setIsSavingType] = useState(false);
    const [typeError, setTypeError] = useState<string | null>(null);
    const totals = totalPerUnit(rows ?? []);

    function toggle() {
        setIsOpen(!isOpen);
        setWasOpened(true);
    }

    //The field shows the saved type, so it goes back by itself if the save fails
    function saveType(vehicleType: string | null) {
        setIsSavingType(true);
        setTypeError(null);

        updateVehicleType(vehicle.registrationNumber, vehicleType)
            .then(() => onTypeSaved(vehicleType))
            .catch((error: Error) => setTypeError(error.message))
            .finally(() => setIsSavingType(false));
    }

    const typeSelect = (
        <select id={`type-${vehicle.registrationNumber}`} className="form-select form-select-sm w-auto"
            value={vehicle.vehicleType ?? ""}
            disabled={isSavingType || !canWrite}
            onChange={(event) => saveType(event.target.value || null)}>
            <option value="">Ingen typ</option>
            {vehicleTypes.map((type) => <option key={type} value={type}>{type}</option>)}
        </select>
    );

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
            <tr className={isOpen ? "energy-row energy-row-open" : "energy-row"} onClick={toggle}>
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

            {/* Hidden and not removed, so a half-filled form is still there if the row is closed by mistake */}
            {wasOpened && (
                <tr className="energy-details-row" hidden={!isOpen}>
                    <td></td>
                    <td colSpan={5}>
                        <div className="d-flex align-items-center gap-2 mb-3">
                            <label className="small" htmlFor={`type-${vehicle.registrationNumber}`}>Fordonstyp</label>
                            {canWrite ? typeSelect : <Tooltip text={NO_EDIT_MESSAGE}>{typeSelect}</Tooltip>}
                            {typeError !== null && <span className="small text-danger" role="alert">{typeError}</span>}
                        </div>

                        {rows === null ? fetchText : (
                            <FuelRows registrationNumber={vehicle.registrationNumber} rows={rows} year={year}
                                canWrite={canWrite} onChanged={onFuelChanged}/>
                        )}
                    </td>
                </tr>
            )}
        </>
    );
}

export default VehicleRow;
