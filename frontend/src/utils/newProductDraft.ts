// Helpers for the row that creates a new product.
import type { MaterialLineRequest } from "../types/materialLine";
import type { CreateProductRequest, NewProductDraft, NewProductErrors, UpdateProductRequest } from "../types/product";
import { createNewDraft, findLineErrors, lineDraftToRequest } from "./materialLineDraft";
import { toNumber } from "./productDraft";

// Same limits as CreateSoldProductRequest and MaterialLineRequest in the backend
const maxKwhPerYear = 1_000_000_000;
const maxLifetimeYears = 1_000;

export function createNewProductDraft(year: number): NewProductDraft {
    return {
        name: "",
        articleNo: "",
        groupId: null,
        kwhPerYear: "",
        lifetimeYears: "",
        measurementQuality: "estimated",
        comment: "",
        line: createNewDraft(year),
    };
}

// A new product needs a name, an article number and one sale. The sale is what puts it in
// the report since the report only lists products that were sold during the year.
export function findNewProductErrors(draft: NewProductDraft, year: number): NewProductErrors {
    const errors: NewProductErrors = {};

    if (draft.name.trim() === "") {
        errors.name = "Ange ett namn.";
    }

    if (draft.articleNo.trim() === "") {
        errors.articleNo = "Ange ett artikelnummer.";
    }

    const kwh = toNumber(draft.kwhPerYear);
    if (draft.kwhPerYear.trim() !== "" && (kwh === null || kwh < 0 || kwh > maxKwhPerYear)) {
        errors.kwhPerYear = "Ange mellan 0 och 1 000 000 000.";
    }

    const lifetime = toNumber(draft.lifetimeYears);
    if (draft.lifetimeYears.trim() !== "" && (lifetime === null || lifetime <= 0 || lifetime > maxLifetimeYears)) {
        errors.lifetimeYears = "Ange mer än 0 och högst 1 000.";
    }

    // The first sale follows the same rules as every other sales line. An empty quantity
    // is an error there, which is what keeps Spara off until it is filled in.
    const lineErrors = findLineErrors(draft.line);

    if (lineErrors.quantity !== undefined) {
        errors.quantity = lineErrors.quantity;
    }

    if (lineErrors.date !== undefined) {
        errors.date = lineErrors.date;
    } else if (Number(draft.line.date.slice(0, 4)) !== year) {
        errors.date = "Välj ett datum under " + year + ".";
    }

    return errors;
}

// True as soon as the user has typed or chosen anything at all. 
export function isNewProductDraftTouched(draft: NewProductDraft, year: number): boolean {
    const empty = createNewProductDraft(year);

    return (
        draft.name !== empty.name ||
        draft.articleNo !== empty.articleNo ||
        draft.groupId !== empty.groupId ||
        draft.kwhPerYear !== empty.kwhPerYear ||
        draft.lifetimeYears !== empty.lifetimeYears ||
        draft.measurementQuality !== empty.measurementQuality ||
        draft.comment !== empty.comment ||
        draft.line.quantity !== empty.line.quantity ||
        draft.line.date !== empty.line.date ||
        draft.line.measurementQuality !== empty.line.measurementQuality ||
        draft.line.comment !== empty.line.comment
    );
}

export function newProductToRequest(draft: NewProductDraft): CreateProductRequest {
    return {
        name: draft.name.trim(),
        articleNo: draft.articleNo.trim(),
        groupId: draft.groupId,
        kwhPerYear: toNumber(draft.kwhPerYear),
        lifetimeYears: toNumber(draft.lifetimeYears),
    };
}

export function newProductToLineRequest(draft: NewProductDraft, productId: string): MaterialLineRequest {
    return lineDraftToRequest(draft.line, productId);
}

// The create call stores the product as estimated and without a comment
export function needsSecondSave(draft: NewProductDraft): boolean {
    return draft.measurementQuality !== "estimated" || draft.comment.trim() !== "";
}

export function newProductToUpdateRequest(draft: NewProductDraft): UpdateProductRequest {
    return {
        groupId: draft.groupId,
        updateGroup: false,
        kwhPerYear: toNumber(draft.kwhPerYear),
        lifetimeYears: toNumber(draft.lifetimeYears),
        measurementQuality: draft.measurementQuality,
        comment: draft.comment.trim() === "" ? null : draft.comment.trim(),
    };
}

