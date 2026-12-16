// Helpers for the purchase row that is being edited
import type { SupplierOption } from "../Services/suppliersService";
import type { PurchaseFormData, PurchaseType } from "../types/purchases";

export const emptyPurchaseDraft: PurchaseFormData = {
    name: "",
    supplierId: "",
    accountNo: "",
    amount: "",
    transactionDate: "",
    measurementQuality: "measured",
    comment: "",
};

// The backend calls two of the fields something else than the form does.
export function errorKeyFor(field: keyof PurchaseFormData): string {
    if (field === "name") { return "goodsName"; }
    if (field === "amount") { return "value"; }
    return field;
}

// Users can enter either "," or "." (1234,5 / 1234.5)
export function normalizeAmount(amount: string): string {
    return amount.trim().replace(",", ".");
}

// Field by field, not JSON.stringify. Key order would make that fragile.
export function isDirty(draft: PurchaseFormData, saved: PurchaseFormData): boolean {
    return (
        draft.name !== saved.name ||
        draft.supplierId !== saved.supplierId ||
        draft.accountNo !== saved.accountNo ||
        draft.amount !== saved.amount ||
        draft.transactionDate !== saved.transactionDate ||
        draft.measurementQuality !== saved.measurementQuality ||
        draft.comment !== saved.comment
    );
}

// A number, with at most two decimals.
function isValidAmount(amount: string): boolean {
    if (!Number.isFinite(Number(amount))) {
        return false;
    }

    const decimals = amount.split(".")[1];
    return decimals === undefined || decimals.length <= 2;
}

type ValidateOptions = {
    draft: PurchaseFormData;
    type: PurchaseType;
    selectedPeriod: string;
    suppliers: SupplierOption[] | null;
};

// Same rules as PurchaseForm uses, so both ways of editing behave alike.
export function findPurchaseErrors({ draft, type, selectedPeriod, suppliers }: ValidateOptions): Record<string, string> {
    const errors: Record<string, string> = {};

    const amount = normalizeAmount(draft.amount);

    const supplierExists = (suppliers ?? []).some(
        (supplier) => supplier.id === draft.supplierId
    );

    if (type === "services" && !draft.name.trim()) {
        errors.goodsName = "Ange tjänstens namn.";
    }

    if (type === "goods" && !supplierExists) {
        errors.supplierId = "Välj en leverantör från listan.";
    }

    if (!amount) {
        errors.value = "Ange beloppet i SEK.";
    } else if (!isValidAmount(amount)) {
        errors.value = "Ange ett giltigt belopp med högst två decimaler.";
    } else if (type === "services" && Number(amount) < 0) {
        errors.value = "Beloppet för en tjänst får inte vara negativt.";
    }

    if (!draft.transactionDate) {
        errors.transactionDate = "Ange datum.";
    } else if (!draft.transactionDate.startsWith(selectedPeriod + "-")) {
        errors.transactionDate = "Datumet måste tillhöra den valda rapporteringsperioden.";
    }

    return errors;
}
