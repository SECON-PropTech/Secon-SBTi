import type { AtmozPurchasedGoodsExport } from "../types/atmozExport";

/** Fetches the year's purchased goods as rows for the Atmoz collection file. */
export async function getAtmozPurchasedGoodsExport(year: string, signal: AbortSignal): Promise<AtmozPurchasedGoodsExport> {
    const response = await fetch(`/api/scope31/atmoz-export/goods?year=${encodeURIComponent(year)}`, {
        credentials: "include",
        signal,
    });

    if (response.status === 401) throw new Error("Du behöver vara inloggad för att exportera till Atmoz.");
    if (response.status === 403) throw new Error("Du saknar behörighet att exportera till Atmoz.");
    if (!response.ok) throw new Error("Kunde inte hämta raderna till Atmoz. Försök igen.");
    return response.json();
}
