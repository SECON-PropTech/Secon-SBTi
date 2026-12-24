import { useEffect, useState } from "react";
import type { Vehicle } from "../types/vehicle";
import { getVehicles } from "../Services/vehicleService";

// Page for registering vehicles by their registration number (FK-S.02.1).
function Vehicles() {
    const [vehicles, setVehicles] = useState<Vehicle[] | null>(null);
    const [loadError, setLoadError] = useState<string | null>(null);

    useEffect(() => {
        getVehicles()
            .then(setVehicles)
            .catch((error: Error) => setLoadError(error.message));
    }, []);

    return (
        <div>
            <div className="mb-4">
                <h1 className="fs-2 my-1">Fordon</h1>
                <p className="mb-0">Secons fordon, med registreringsnummer och fordonstyp.</p>
            </div>

            {loadError !== null && <div className="alert alert-danger" role="alert">{loadError}</div>}

            {vehicles === null && loadError === null && <p>Laddar ...</p>}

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
