import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import { TriangleAlert } from "lucide-react";
import type { Vehicle, VehicleUsage } from "../types/vehicle";
import { createVehicle, getVehicles, getVehicleUsage } from "../Services/vehicleService";
import { findRegistrationNumberError, vehicleTypes } from "../utils/newVehicleDraft";
import "../components/Scope311/EnergyConsumption.css";
import YearPicker from "../components/Scope311/YearPicker";
import VehicleRow from "../components/Vehicles/VehicleRow";
import { usePermissions } from "../hooks/usePermissions";

const emptyDraft: Vehicle = { registrationNumber: "", vehicleType: null };

// Page for registering vehicles by their registration number (FK-S.02.1) and seeing their fuel per year (FK-S.02).
function Vehicles() {
    const [vehicles, setVehicles] = useState<Vehicle[] | null>(null);
    const [loadError, setLoadError] = useState<string | null>(null);
    const [draft, setDraft] = useState<Vehicle>(emptyDraft);
    const [numberError, setNumberError] = useState<string | null>(null);
    const [saveError, setSaveError] = useState<string | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const [isSaving, setIsSaving] = useState(false);
    const canWrite = usePermissions().can("WriteVehicles");
    const [year, setYear] = useState(new Date().getFullYear());
    //the fuel for every vehicle in the chosen year. null until it is fetched
    const [usage, setUsage] = useState<VehicleUsage[] | null>(null);
    const [usageError, setUsageError] = useState<string | null>(null);
    //counts up when a fuel row is changed, so the totals come from the backend again
    const [reloadCount, setReloadCount] = useState(0);

    useEffect(() => {
        getVehicles()
            .then(setVehicles)
            .catch((error: Error) => setLoadError(error.message));
    }, []);

    useEffect(() => {
        //false once another year is chosen, so a slow answer for the old year is ignored
        let active = true;

        getVehicleUsage(year)
            .then((rows) => {
                if (active) {
                    setUsage(rows);
                    setUsageError(null);
                }
            })
            .catch((error: Error) => {
                if (active) {
                    //the old rows would make fuel that was just saved look missing
                    setUsage(null);
                    setUsageError(error.message);
                }
            });

        return () => { active = false; };
    }, [year, reloadCount]);

    function handleYearChange(newYear: number) {
        setYear(newYear);
        setUsage(null);
        setUsageError(null);
    }

    const missingCount = usage === null || vehicles === null ? 0 : vehicles.filter((vehicle) =>
        !usage.some((row) => row.registrationNumber === vehicle.registrationNumber)).length;
    const withoutVehicleCount = usage?.filter((row) => row.registrationNumber === null).length ?? 0;

    async function handleAdd(event: FormEvent) {
        event.preventDefault();

        const missingNumber = findRegistrationNumberError(draft.registrationNumber);
        setNumberError(missingNumber);
        setSaveError(null);
        setNotice(null);

        if (missingNumber !== null) {
            return;
        }

        setIsSaving(true);

        try {
            const saved = await createVehicle(draft);

            // Same order as the backend sends the list in
            setVehicles((current) => [...(current ?? []), saved].sort((a, b) =>
                a.registrationNumber.localeCompare(b.registrationNumber, "sv")));
            setNotice(`${saved.registrationNumber} är registrerat.`);
            setDraft(emptyDraft);
        } catch (error) {
            setSaveError((error as Error).message);
        } finally {
            setIsSaving(false);
        }
    }

    return (
        <div className="energy-page">
            <div className="d-flex justify-content-between align-items-start gap-3 mb-4">
                <div>
                    <h1 className="fs-2 my-1">Fordon</h1>
                    <p className="mb-0">Secons fordon och deras drivmedel under valt år.</p>
                </div>
                <YearPicker year={year} onChange={handleYearChange}/>
            </div>

            {loadError !== null && <div className="alert alert-danger" role="alert">{loadError}</div>}
            {usageError !== null && loadError === null && <div className="alert alert-danger" role="alert">{usageError}</div>}
            {notice !== null && <div className="alert alert-success" role="status">{notice}</div>}
            {saveError !== null && <div className="alert alert-danger" role="alert">{saveError}</div>}

            {vehicles === null && loadError === null && <p>Laddar ...</p>}

            {vehicles !== null && (
                <>
                    <h2 className="fs-5">Lägg till fordon</h2>

                    <form className="row g-2 align-items-end mb-4" onSubmit={handleAdd}>
                        <div className="col-auto">
                            <label className="form-label" htmlFor="new-vehicle-number">Registreringsnummer</label>
                            <input
                                id="new-vehicle-number"
                                className={numberError === null ? "form-control" : "form-control is-invalid"}
                                placeholder="t.ex. ABC123"
                                aria-invalid={numberError !== null}
                                aria-describedby="new-vehicle-number-error"
                                value={draft.registrationNumber}
                                disabled={isSaving}
                                onChange={(event) => {
                                    setDraft({ ...draft, registrationNumber: event.target.value });
                                    setNumberError(null);
                                }}/>
                        </div>

                        <div className="col-auto">
                            <label className="form-label" htmlFor="new-vehicle-type">Fordonstyp (valfri)</label>
                            <select
                                id="new-vehicle-type"
                                className="form-select"
                                value={draft.vehicleType ?? ""}
                                disabled={isSaving}
                                onChange={(event) => setDraft({ ...draft, vehicleType: event.target.value || null })}>
                                <option value="">Välj typ</option>
                                {vehicleTypes.map((type) => <option key={type} value={type}>{type}</option>)}
                            </select>
                        </div>

                        <div className="col-auto">
                            <button type="submit" className="btn btn-primary" disabled={isSaving}>Lägg till</button>
                        </div>

                        {/* On its own row, so the fields stay in line when the error shows */}
                        {numberError !== null && (
                            <div id="new-vehicle-number-error" className="col-12 small text-danger" role="alert">
                                {numberError}
                            </div>
                        )}
                    </form>
                </>
            )}

            {vehicles?.length === 0 && <p className="text-secondary">Inga fordon är registrerade ännu.</p>}

            {vehicles !== null && vehicles.length > 0 && (
                <>
                    {usage !== null && (
                        <p role="status">
                            {vehicles.length - missingCount} av {vehicles.length} fordon har drivmedel för {year}.
                            {missingCount > 0 && (
                                <span className="energy-missing-text ms-2">
                                    <TriangleAlert size={16} className="me-1" aria-hidden="true"/>
                                    {missingCount} saknar uppgift
                                </span>
                            )}
                        </p>
                    )}

                    {withoutVehicleCount > 0 && (
                        <div className="alert alert-warning">
                            {withoutVehicleCount} {withoutVehicleCount === 1 ? "rad" : "rader"} med drivmedel för {year} saknar
                            registreringsnummer och syns därför inte i listan.
                        </div>
                    )}

                    <div className="table-responsive">
                        <table className="table align-middle">
                            <thead className="energy-table-header">
                                <tr>
                                    <th className="energy-chevron-cell"></th>
                                    <th>Registreringsnummer</th>
                                    <th>Fordonstyp</th>
                                    <th>Drivmedel</th>
                                    <th className="text-end">Totalt</th>
                                    <th>Källa</th>
                                </tr>
                            </thead>

                            <tbody>
                                {vehicles.map((vehicle) => (
                                    <VehicleRow key={vehicle.registrationNumber} vehicle={vehicle} year={year} canWrite={canWrite}
                                        onFuelChanged={() => setReloadCount((count) => count + 1)}
                                        onTypeSaved={(vehicleType) => setVehicles((current) => current?.map((other) =>
                                            other.registrationNumber === vehicle.registrationNumber
                                                ? { ...other, vehicleType } : other) ?? null)}
                                        rows={usage?.filter((row) => row.registrationNumber === vehicle.registrationNumber) ?? null}
                                        fetchText={usageError === null ? "Hämtar drivmedel ..." : "Drivmedel kunde inte hämtas"}/>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </>
            )}
        </div>
    );
}

export default Vehicles;
