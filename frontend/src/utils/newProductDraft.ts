// Helpers for the row that creates a new product.
import type { MaterialLineRequest } from "../types/materialLine";
import type { CreateProductRequest, NewProductDraft, NewProductErrors, UpdateProductRequest } from "../types/product";
import { defaultDate } from "./materialLineDraft";
import { toNumber } from "./productDraft";

// Same limits as CreateSoldProductRequest and MaterialLineRequest in the backend
const maxKwhPerYear = 1_000_000_000;
const maxLifetimeYears = 1_000;
const maxQuantity = 1_000_000_000;

export function createNewProductDraft(year: number): NewProductDraft {
    return {
        name: "",
        articleNo: "",
        groupId: null,
        kwhPerYear: "",
        lifetimeYears: "",
        measurementQuality: "estimated",
        comment: "",
        quantity: "",
        date: defaultDate(year),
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

    const quantity = toNumber(draft.quantity);
    if (quantity === null || quantity < 0) {
        errors.quantity = "Ange 0 eller mer.";
    } else if (quantity > maxQuantity) {
        errors.quantity = "Högst 1 000 000 000.";
    } else if (!Number.isInteger(quantity)) {
        errors.quantity = "Ange ett helt antal.";
    }

    if (draft.date === "") {
        errors.date = "Välj ett datum.";
    } else if (Number(draft.date.slice(0, 4)) !== year) {
        // The product would be saved but stay invisible, since the table shows one year.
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
        draft.quantity !== empty.quantity ||
        draft.date !== empty.date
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
    return {
        productId: productId,
        quantity: toNumber(draft.quantity),
        date: draft.date,
        measurementQuality: "estimated",
        comment: null,
    };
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

