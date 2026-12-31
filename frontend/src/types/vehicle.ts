import type { MeasurementQuality } from "./energyConsumption";

// One vehicle, both when it is sent to and read from the backend. Null vehicle type means "not set".
export type Vehicle = {
    registrationNumber: string;
    vehicleType: string | null;
};

// The body for POST and PUT /api/vehicle-usage. The backend replaces every field.
export type VehicleUsageRequest = {
    registrationNumber: string;
    fuelType: string;
    //only set for electricity
    energyOrigin: string | null;
    date: string;
    value: number;
    unit: "liter" | "kWh";
    measurementQuality: MeasurementQuality;
    comment: string | null;
    //"okq8" or "autoplan". Null means registered by hand
    sourceSystem: string | null;
};

// One saved fuel row. The database allows a row without a vehicle.
export type VehicleUsage = Omit<VehicleUsageRequest, "registrationNumber"> & {
    id: string;
    registrationNumber: string | null;
};

// The values while a fuel row is being edited, as they stand in the fields.
export type VehicleUsageDraft = {
    fuelType: string;
    energyOrigin: string;
    date: string;
    value: string;
    measurementQuality: MeasurementQuality;
    comment: string;
    //empty means registered by hand
    sourceSystem: string;
};

// One message per field that is wrong
export type VehicleUsageErrors = Partial<Record<"fuelType" | "date" | "value" | "comment", string>>;

// What a vehicle has used in one unit
export type UnitTotal = {
    unit: VehicleUsage["unit"];
    total: number;
    fuels: string[];
    sources: string[];
};
