import type { AtmozScope311ExportResponse } from "../types/atmozScope311Export";

export async function getAtmozScope311Export(
    year: number,
    signal: AbortSignal
): Promise<AtmozScope311ExportResponse> {
    const response = await fetch(
        `/api/scope311/atmoz-export/products?year=${encodeURIComponent(year)}`,
        {
            credentials: "include",
            signal,
        }
    );

    if (response.status === 401) {
        throw new Error("Du behöver vara inloggad för att exportera.");
    }

    if (response.status === 403) {
        throw new Error("Du saknar behörighet att exportera Scope 3.11.");
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta exportunderlaget. Försök igen.");
    }

    return response.json();
}