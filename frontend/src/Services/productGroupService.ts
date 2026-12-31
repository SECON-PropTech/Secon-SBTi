// Communicates with ProductGroupsController in the backend API
// The list is fetched with getProductGroups in soldProductsService.ts
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission.ts";
import { firstErrorMessage } from "./productService.ts";

export async function createProductGroup(name: string): Promise<void> {
    const response = await send("/api/product-groups", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ name, description: null }),
    });

    // 400 - a missing, too long or already used name
    if (response.status === 400) {
        throw new Error(firstErrorMessage(await response.json().catch(() => ({}))));
    }

    if (!response.ok) {
        throw new Error("Kunde inte spara produktgruppen (" + response.status + ")");
    }
    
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

