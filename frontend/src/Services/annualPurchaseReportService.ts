import type { AnnualPurchaseReport } from "../types/annualPurchaseReport";

export async function getAnnualPurchaseReport(year: string, signal: AbortSignal): Promise<AnnualPurchaseReport> {
    const response = await fetch(`/api/scope31/annual-report?year=${encodeURIComponent(year)}`, {
        credentials: "include",
        signal,
    });

    if (response.status === 401) throw new Error("Du behöver vara inloggad för att se årsrapporten.");
    if (response.status === 403) throw new Error("Du saknar behörighet att se årsrapporten.");
    if (!response.ok) throw new Error("Kunde inte hämta årsrapporten. Försök igen.");
    return response.json();
}
