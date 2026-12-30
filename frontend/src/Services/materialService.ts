// Communicates with MaterialsController and WasteTreatmentsController in the backend API
import type { Material, Treatment } from "../types/material";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";

// All materials with their treatment, sorted by name
export async function getMaterials(): Promise<Material[]> {
    const response = await send("/api/materials", { method: "GET" });

    if (!response.ok) {
        throw new Error("Kunde inte hämta material (" + response.status + ")");
    }

    return await response.json() as Material[];
}

// All treatments, also those no material uses
export async function getTreatments(): Promise<Treatment[]> {
    const response = await send("/api/waste-treatments", { method: "GET" });

    if (!response.ok) {
        throw new Error("Kunde inte hämta behandlingar (" + response.status + ")");
    }

    return await response.json() as Treatment[];
}

// The errors that mean the same thing for every call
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
