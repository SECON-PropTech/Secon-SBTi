// Communicates with MaterialsController and WasteTreatmentsController in the backend API
import type { Material, Treatment } from "../types/material";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";
import { firstErrorMessage } from "./productService.ts";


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

// Returns the new treatment, its id is needed to save the material
export async function createTreatment(name: string): Promise<Treatment> {
    const response = await sendJson("/api/waste-treatments", "POST", { name });

    return await response.json() as Treatment;
}

export async function createMaterial(name: string, treatmentId: string): Promise<void> {
    await sendJson("/api/materials", "POST", { name, treatmentId });
}

export async function updateMaterialTreatment(materialId: string, treatmentId: string): Promise<void> {
    await sendJson("/api/materials/" + materialId + "/treatment", "PUT", {treatmentId});
    
}

// Saves something. Throws the message from the backend when it finds something wrong.
async function sendJson(url: string, method: "POST" | "PUT", body: object): Promise<Response> {
    const response = await send(url, {
        method,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
    });

    // 400 - a missing, too long or already used name, or a treatment that doesn't exist
    if (response.status === 400) {
        throw new Error(firstErrorMessage(await response.json().catch(() => ({}))));
    }

    if (!response.ok) {
        throw new Error("Kunde inte spara (" + response.status + ")");
    }

    return response;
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
