// Communicates with VehiclesController in the backend API
import type { Vehicle } from "../types/vehicle";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";
import { firstErrorMessage } from "./productService.ts";

// All registered vehicles, sorted by registration number.
export async function getVehicles(): Promise<Vehicle[]> {
    const response = await send({ method: "GET" });

    if (!response.ok) {
        throw new Error("Kunde inte hämta fordon (" + response.status + ")");
    }

    return await response.json() as Vehicle[];
}

// Registers a vehicle. Returns it as it was saved, since the backend turns "abc 123" into "ABC123".
export async function createVehicle(vehicle: Vehicle): Promise<Vehicle> {
    const response = await send({
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(vehicle),
    });

    //400 - a missing, too long or already registered number. An answer that isn't json gives the general message.
    if (response.status === 400) {
        throw new Error(firstErrorMessage(await response.json().catch(() => ({}))));
    }

    if (!response.ok) {
        throw new Error("Kunde inte spara fordonet (" + response.status + ")");
    }

    return await response.json() as Vehicle;
}

// The errors that mean the same thing for both calls.
async function send(init: RequestInit): Promise<Response> {
    let response: Response;
    try {
        response = await fetch("/api/vehicles", { ...init, credentials: "include" });
    } catch {
        throw new Error("Kunde inte nå servern. Kontrollera anslutningen och försök igen.");
    }

    if (response.status === 401) {
        throw new Error("Du är inte inloggad. Logga in igen.");
    }

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    return response;
}
