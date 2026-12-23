import type { MeasurementQuality } from "./energyConsumption";
import type { MaterialLineDraft } from "./materialLine";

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

// the body for POST /api/products
// Measurement quality and comment are missing on purpose
export type CreateProductRequest = {
    name: string;
    articleNo: string | null;
    groupId: string | null;
    kwhPerYear: number | null;
    lifetimeYears: number | null;
};

export type ProductDraft = {
    groupId: string | null;
    originalGroupId: string | null;
    kwhPerYear: string;
    lifetimeYears: string;
    measurementQuality: MeasurementQuality;
    comment: string;
};

// The values while a new product is being filled in. The line is the first sale, saved
//  with the product
export type NewProductDraft = {
    name: string;
    articleNo: string;
    groupId: string | null;
    kwhPerYear: string;
    lifetimeYears: string;
    measurementQuality: MeasurementQuality;
    comment: string;
    line: MaterialLineDraft;
};


// which field the mouse should start in
export type EditField = "kwhPerYear" | "lifetimeYears" | "groupId" | "comment";

// One message per field that is wrong, for example { lifetimeYears: "Ange en livslängd över 0"}
export type DraftErrors = Partial<Record<EditField, string>>;

export type NewProductField = "name" | "articleNo" | "kwhPerYear" | "lifetimeYears" | "quantity" | "date";

export type NewProductErrors = Partial<Record<NewProductField, string>>;
