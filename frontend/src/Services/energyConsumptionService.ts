//Communicates with Scope311Controller in backend API
import type { EnergyConsumptionResponse } from "../types/energyConsumption";
import { NO_PERMISSION_MESSAGE } from "../utils/noPermission";

//Gets the energy consumption for one year from backend
export async function getEnergyConsumption(year: number): Promise<EnergyConsumptionResponse> {
    const response = await fetch("/api/scope311?year=" + year);

    if (response.status === 403) {
        throw new Error(NO_PERMISSION_MESSAGE);
    }

    //respnse.ok is false if the backed answered with an error
    if (!response.ok) {
        throw new Error("Kunde inte hämta data. Kontrollera att backend körs och att databasen är igång");
    }
    return await response.json();
}