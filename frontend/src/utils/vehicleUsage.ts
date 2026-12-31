import type { UnitTotal, VehicleUsage, VehicleUsageDraft, VehicleUsageErrors, VehicleUsageRequest } from "../types/vehicle";
import { defaultDate, findDateError } from "./materialLineDraft.ts";
import { toNumber } from "./productDraft.ts";

// Same lists as VehicleUsageRequest in the backend
export const fuelTypes = ["Bensin", "Bensinhybrid", "Biogas", "Diesel", "Dieselhybrid", "El", "E85",
    "Fordonsgas", "HVO", "Hybrid", "RME", "Övrigt"];
export const energyOrigins = ["Ospecificerat", "Förnybar ospec.", "Vattenkraft", "Vindkraft", "Solel", "Kärnkraft", "Övrigt"];

// The empty key is a row registered by hand
export const sourceNames: Record<string, string> = { "": "Manuell", okq8: "OKQ8", autoplan: "Autoplan" };

export function sourceName(sourceSystem: string | null): string {
    return sourceNames[sourceSystem ?? ""] ?? sourceSystem;
}

export function unitFor(fuelType: string): VehicleUsage["unit"] {
    return fuelType === "El" ? "kWh" : "liter";
}

// One total per unit, since litres and kWh can't be added together.
// No rows gives an empty list, so a missing value never looks like 0.
export function totalPerUnit(rows: VehicleUsage[]): UnitTotal[] {
    const totals: UnitTotal[] = [];

    for (const unit of ["liter", "kWh"] as const) {
        const unitRows = rows.filter((row) => row.unit === unit);

        if (unitRows.length > 0) {
            totals.push({
                unit,
                total: unitRows.reduce((sum, row) => sum + row.value, 0),
                fuels: [...new Set(unitRows.map((row) => row.fuelType))],
                sources: [...new Set(unitRows.map((row) => sourceName(row.sourceSystem)))],
            });
        }
    }
    return totals;
}

export function createNewUsageDraft(year: number): VehicleUsageDraft {
    return {
        fuelType: "",
        energyOrigin: "Ospecificerat",
        date: defaultDate(year),
        value: "",
        //a row added by hand is an estimate until someone says otherwise
        measurementQuality: "estimated",
        comment: "",
        sourceSystem: "",
    };
}

export function createUsageDraft(row: VehicleUsage): VehicleUsageDraft {
    return {
        fuelType: row.fuelType,
        energyOrigin: row.energyOrigin ?? "Ospecificerat",
        date: row.date,
        value: String(row.value).replace(".", ","),
        measurementQuality: row.measurementQuality,
        comment: row.comment ?? "",
        sourceSystem: row.sourceSystem ?? "",
    };
}

// Empties the amount when the unit changes, so 40 litres can't become 40 kWh.
export function changeFuelType(draft: VehicleUsageDraft, fuelType: string): VehicleUsageDraft {
    const unitChanged = draft.fuelType !== "" && unitFor(draft.fuelType) !== unitFor(fuelType);

    return { ...draft, fuelType, value: unitChanged ? "" : draft.value };
}

export function findUsageErrors(draft: VehicleUsageDraft): VehicleUsageErrors {
    const errors: VehicleUsageErrors = {};

    if (draft.fuelType === "") {
        errors.fuelType = "Välj ett drivmedel.";
    }

    const value = toNumber(draft.value);
    if (value === null || value < 0) {
        errors.value = "Ange en mängd som är 0 eller mer.";
    } else if (value > 1_000_000_000) {
        errors.value = "Högst 1 000 000 000.";
    }

    const dateError = findDateError(draft.date);
    if (dateError !== null) {
        errors.date = dateError;
    }

    if (draft.comment.trim().length > 2000) {
        errors.comment = "Högst 2 000 tecken.";
    }
    return errors;
}

// Only called when findUsageErrors finds nothing, so the amount is always a number here.
export function usageDraftToRequest(draft: VehicleUsageDraft, registrationNumber: string): VehicleUsageRequest {
    return {
        registrationNumber,
        fuelType: draft.fuelType,
        energyOrigin: draft.fuelType === "El" ? draft.energyOrigin : null,
        date: draft.date,
        value: toNumber(draft.value) as number,
        unit: unitFor(draft.fuelType),
        measurementQuality: draft.measurementQuality,
        comment: draft.comment.trim() || null,
        sourceSystem: draft.sourceSystem || null,
    };
}
