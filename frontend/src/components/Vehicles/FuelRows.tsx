import { useState } from "react";
import { CircleCheck, CircleCheckBig, EqualApproximately, Fuel, Pencil, Trash2 } from "lucide-react";
import type { VehicleUsage, VehicleUsageDraft } from "../../types/vehicle";
import { createVehicleUsage, deleteVehicleUsage, updateVehicleUsage } from "../../Services/vehicleService";
import { formatDate, formatNumber } from "../../utils/format";
import { NO_EDIT_MESSAGE } from "../../utils/noPermission";
import { createNewUsageDraft, createUsageDraft, sourceName, usageDraftToRequest } from "../../utils/vehicleUsage";
import AddButton from "../Scope311/AddButton";
import ConfirmDeleteDialog from "../Scope311/ConfirmDeleteDialog";
import Tooltip from "../Scope311/Tooltip";
import FuelForm from "./FuelForm";

type Props = {
    registrationNumber: string;
    rows: VehicleUsage[];
    year: number;
    canWrite: boolean;
    onChanged: () => void;
};

// The fuel rows behind the totals of one vehicle. Rows are added, changed and removed here.
function FuelRows({ registrationNumber, rows, year, canWrite, onChanged }: Props) {
    //"new" while adding, the row id while changing, null when nothing is edited
    const [editingId, setEditingId] = useState<string | null>(null);
    const [draft, setDraft] = useState<VehicleUsageDraft>(() => createNewUsageDraft(year));
    const [rowToDelete, setRowToDelete] = useState<VehicleUsage | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [savedYear, setSavedYear] = useState<string | null>(null);
    //true while a save or a delete is on its way to the backend
    const [isBusy, setIsBusy] = useState(false);
    //false if someone else has removed the row, so the buttons come back
    const isEditing = editingId === "new" || rows.some((row) => row.id === editingId);

    function startEdit(id: string, newDraft: VehicleUsageDraft) {
        setEditingId(id);
        setDraft(newDraft);
        setError(null);
    }

    function closeEdit() {
        setEditingId(null);
        setError(null);
    }

    function save() {
        const body = usageDraftToRequest(draft, registrationNumber);
        const draftYear = draft.date.slice(0, 4);
        setIsBusy(true);
        setError(null);

        (editingId === "new" ? createVehicleUsage(body) : updateVehicleUsage(editingId!, body))
            .then(() => {
                closeEdit();
                onChanged();
                //the row isn't in the year on screen, say where it went
                if (draftYear !== String(year)) {
                    setSavedYear(draftYear);
                    window.setTimeout(() => setSavedYear(null), 4000);
                }
            })
            .catch((error: Error) => setError(error.message))
            .finally(() => setIsBusy(false));
    }

    function remove(row: VehicleUsage) {
        setIsBusy(true);
        setError(null);

        deleteVehicleUsage(row.id)
            .then(onChanged)
            .catch((error: Error) => setError(error.message))
            .finally(() => {
                setRowToDelete(null);
                setIsBusy(false);
            });
    }

    const form = <FuelForm draft={draft} isSaving={isBusy} onChange={setDraft} onSave={save} onCancel={closeEdit}/>;

    return (
        <>
            <div className="energy-sales-header">
                <Fuel size={16}/>
                <h3 className="energy-sales-title">Drivmedel {year}</h3>
            </div>

            {error !== null && <div className="alert alert-danger py-2" role="alert">{error}</div>}

            {rows.length === 0 && !isEditing && (
                <p className="text-secondary small mb-0">Inget drivmedel registrerat för {year}.</p>
            )}

            {rows.length > 0 && (
                <table className="energy-sales-table">
                    <thead>
                        <tr>
                            <th>Datum</th>
                            <th>Drivmedel</th>
                            <th className="text-end">Mängd</th>
                            <th>Datakvalitet</th>
                            <th>Källa</th>
                            <th>Kommentar</th>
                            <th></th>
                        </tr>
                    </thead>

                    <tbody>
                        {rows.map((row) => {
                            if (row.id === editingId) {
                                return <tr key={row.id}><td colSpan={7}>{form}</td></tr>;
                            }

                            const isMeasured = row.measurementQuality === "measured";
                            const rowName = `${row.fuelType} ${formatDate(row.date)}`;

                            return (
                                <tr key={row.id}>
                                    <td className="text-nowrap">{formatDate(row.date)}</td>
                                    <td>
                                        {row.fuelType}
                                        {row.energyOrigin !== null && (
                                            <div className="small text-secondary">Ursprung: {row.energyOrigin}</div>
                                        )}
                                    </td>
                                    <td className="text-end fw-semibold text-nowrap">{formatNumber(row.value)} {row.unit}</td>
                                    <td>
                                        <span className="energy-sales-quality">
                                            {isMeasured ? <CircleCheckBig size={14}/> : <EqualApproximately size={14}/>}
                                            {isMeasured ? "Verifierad" : "Uppskattad"}
                                        </span>
                                    </td>
                                    <td>{sourceName(row.sourceSystem)}</td>
                                    <td className="text-break">
                                        {row.comment ?? <span className="energy-no-comment text-nowrap">Ingen kommentar</span>}
                                    </td>
                                    {/* Off while another row is edited, so what is typed there isn't lost */}
                                    <td className="text-end text-nowrap">
                                        <Tooltip text={canWrite ? "Redigera drivmedel" : NO_EDIT_MESSAGE}>
                                            <button type="button" aria-label={`Redigera ${rowName}`}
                                                className="btn btn-sm energy-edit-button"
                                                disabled={!canWrite || isEditing}
                                                onClick={() => startEdit(row.id, createUsageDraft(row))}>
                                                <Pencil size={16}/>
                                            </button>
                                        </Tooltip>
                                        <Tooltip text={canWrite ? "Ta bort drivmedel" : NO_EDIT_MESSAGE}>
                                            <button type="button" aria-label={`Ta bort ${rowName}`}
                                                className="btn btn-sm energy-edit-button"
                                                disabled={!canWrite || isEditing}
                                                onClick={() => setRowToDelete(row)}>
                                                <Trash2 size={16}/>
                                            </button>
                                        </Tooltip>
                                    </td>
                                </tr>
                            );
                        })}
                    </tbody>
                </table>
            )}

            {editingId === "new" && form}

            {!isEditing && (
                <div className="energy-sales-footer">
                    <AddButton text="Lägg till drivmedel" disabled={!canWrite}
                        onClick={() => startEdit("new", createNewUsageDraft(year))}/>
                </div>
            )}

            {savedYear !== null && (
                <div className="energy-saved-toast" role="status">
                    <CircleCheck size={16}/> Raden är sparad under {savedYear}
                </div>
            )}

            {rowToDelete !== null && (
                <ConfirmDeleteDialog title="Ta bort drivmedel?" isDeleting={isBusy}
                    onCancel={() => setRowToDelete(null)}
                    onDelete={() => remove(rowToDelete)}>
                    {rowToDelete.fuelType} {formatDate(rowToDelete.date)} med {formatNumber(rowToDelete.value)} {rowToDelete.unit} tas
                    bort från {registrationNumber}.
                    {rows.length === 1 && ` Fordonet saknar sedan uppgift för ${year}.`}
                </ConfirmDeleteDialog>
            )}
        </>
    );
}

export default FuelRows;
