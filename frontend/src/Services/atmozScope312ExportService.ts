import type {
    AtmozScope312ExportResponse,
} from "../types/atmozScope312Export";

export async function getAtmozScope312Export(
    year: number,
    signal: AbortSignal
): Promise<AtmozScope312ExportResponse> {
    const response = await fetch(
        `/api/scope312/atmoz-export/products?year=${encodeURIComponent(year)}`,
        {
            credentials: "include",
            signal,
        }
    );

    if (response.status === 401) {
        throw new Error("Du behöver vara inloggad för att exportera.");
    }

    if (response.status === 403) {
        throw new Error("Du saknar behörighet att exportera Scope 3.12.");
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta exportunderlaget. Försök igen.");
    }

    return response.json();
}