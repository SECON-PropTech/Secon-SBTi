import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import type { Vehicle } from "../types/vehicle";
import { createVehicle, getVehicles } from "../Services/vehicleService";
import { findRegistrationNumberError } from "../utils/newVehicleDraft";

// Same list as CreateVehicleRequest in the backend
const vehicleTypes = ["Bil", "Skåpbil", "Buss", "Lastbil", "Grävmaskin"];

const emptyDraft: Vehicle = { registrationNumber: "", vehicleType: null };

// Page for registering vehicles by their registration number (FK-S.02.1).
function Vehicles() {
    const [vehicles, setVehicles] = useState<Vehicle[] | null>(null);
    const [loadError, setLoadError] = useState<string | null>(null);
    const [draft, setDraft] = useState<Vehicle>(emptyDraft);
    const [numberError, setNumberError] = useState<string | null>(null);
    const [saveError, setSaveError] = useState<string | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const [isSaving, setIsSaving] = useState(false);

    useEffect(() => {
        getVehicles()
            .then(setVehicles)
            .catch((error: Error) => setLoadError(error.message));
    }, []);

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
        <div>
            <div className="mb-4">
                <h1 className="fs-2 my-1">Fordon</h1>
                <p className="mb-0">Secons fordon, med registreringsnummer och fordonstyp.</p>
            </div>

            {loadError !== null && <div className="alert alert-danger" role="alert">{loadError}</div>}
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
                <table className="table align-middle">
                    <thead>
                        <tr>
                            <th>Registreringsnummer</th>
                            <th>Fordonstyp</th>
                        </tr>
                    </thead>

                    <tbody>
                        {vehicles.map((vehicle) => (
                            <tr key={vehicle.registrationNumber}>
                                <td>{vehicle.registrationNumber}</td>
                                <td>{vehicle.vehicleType ?? "–"}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            )}
        </div>
    );
}

export default Vehicles;
