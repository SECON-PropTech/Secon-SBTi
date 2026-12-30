// Communicates with VehiclesController and VehicleUsageController in the backend API
import type { Vehicle, VehicleUsage, VehicleUsageRequest } from "../types/vehicle";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";
import { firstErrorMessage } from "./productService.ts";

// All registered vehicles, sorted by registration number.
export async function getVehicles(): Promise<Vehicle[]> {
    const response = await send("/api/vehicles", { method: "GET" });

    if (!response.ok) {
        throw new Error("Kunde inte hämta fordon (" + response.status + ")");
    }

    return await response.json() as Vehicle[];
}

// Registers a vehicle. Returns it as it was saved, since the backend turns "abc 123" into "ABC123".
export async function createVehicle(vehicle: Vehicle): Promise<Vehicle> {
    const response = await write("POST", "/api/vehicles", "Kunde inte spara fordonet", vehicle);

    return await response.json() as Vehicle;
}

// Null clears the type.
export async function updateVehicleType(registrationNumber: string, vehicleType: string | null): Promise<void> {
    await write("PUT", "/api/vehicles/" + encodeURIComponent(registrationNumber) + "/type",
        "Kunde inte spara fordonstypen", { vehicleType });
}

// The fuel rows for every vehicle in one year, oldest first.
export async function getVehicleUsage(year: number): Promise<VehicleUsage[]> {
    const response = await send("/api/vehicle-usage?year=" + year, { method: "GET" });

    if (!response.ok) {
        throw new Error("Kunde inte hämta drivmedel (" + response.status + ")");
    }

    return await response.json() as VehicleUsage[];
}

export async function createVehicleUsage(usage: VehicleUsageRequest): Promise<void> {
    await write("POST", "/api/vehicle-usage", "Kunde inte spara drivmedlet", usage);
}

export async function updateVehicleUsage(id: string, usage: VehicleUsageRequest): Promise<void> {
    await write("PUT", "/api/vehicle-usage/" + id, "Kunde inte spara drivmedlet", usage);
}

export async function deleteVehicleUsage(id: string): Promise<void> {
    await write("DELETE", "/api/vehicle-usage/" + id, "Kunde inte ta bort drivmedlet");
}

// Sends a change, and explains why if the backend refuses it.
async function write(method: string, url: string, errorText: string, body?: object): Promise<Response> {
    const response = await send(url, {
        method,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
    });

    //400 - the backend found something wrong. An answer that isn't json gives the general message.
    if (response.status === 400) {
        throw new Error(firstErrorMessage(await response.json().catch(() => ({}))));
    }

    //only fuel rows give 404, an unknown vehicle gives 400
    if (response.status === 404) {
        throw new Error("Raden finns inte längre. Ladda om sidan.");
    }

    if (!response.ok) {
        throw new Error(errorText + " (" + response.status + ")");
    }

    return response;
}

// The errors that mean the same thing for every call.
async function send(url: string, init: RequestInit): Promise<Response> {
    let response: Response;
    try {
        response = await fetch(url, { ...init, credentials: "include" });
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
