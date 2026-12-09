import type { MeasurementQuality } from "./energyConsumption";

// the body for PUT /api/products/{id}
// The backend replaces all five fields, so we always send all of them.
// Energy fields are replaced. The group changes only when updateGroup is true.
export type UpdateProductRequest = {
    groupId: string | null;
    updateGroup: boolean;
    kwhPerYear: number | null;
    lifetimeYears: number | null;
    measurementQuality: MeasurementQuality;
    comment: string | null;
};

export type ProductDraft = {
    groupId: string | null;
    originalGroupId: string | null;
    kwhPerYear: string;
    lifetimeYears: string;
    measurementQuality: MeasurementQuality;
    comment: string;
};

// which field the mouse should start in
export type EditField = "kwhPerYear" | "lifetimeYears" | "groupId" | "comment";

// One message per field that is wrong, for example { lifetimeYears: "Ange en livslängd över 0"}
export type DraftErrors = Partial<Record<EditField, string>>;