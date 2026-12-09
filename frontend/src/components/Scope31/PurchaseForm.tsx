import { useEffect, useState } from "react";
import {
    getSupplierAllocation,
    type SupplierAllocation,
    type SupplierOption,
} from "../../Services/suppliersService";
import SupplierAllocationList from "./SupplierAllocationList";
import type {FormEvent} from "react";
import type {PurchaseFormData, PurchaseType } from "../../types/purchases";
import {Save, X} from "lucide-react";

/**Information that the form gets from Scope31Overview --- */
type Scope31FormProps = {
    fieldErrors?: Record<string, string[]>;
    suppliers: SupplierOption[] | null;
    supplierLoadError: string;
    type: PurchaseType;
    initialData?: PurchaseFormData;
    isEditing: boolean;
    selectedPeriod: string;
    onSave: (formData: PurchaseFormData) => void;
    onCancel: () => void;

    isSaving?: boolean;
    error?: string;
}

/**Values for new registrations */
const emptyForm: PurchaseFormData = {
    name: "",
    supplierId: "",
    accountNo: "",
    amount: "",
    transactionDate: "",
    measurementQuality: "measured",
    comment: "",
}

const fieldLabels: Record<string, string> = {
  supplierId: "Leverantör",
  transactionDate: "Datum",
  value: "Belopp (SEK)",
  unit: "Enhet",
  measurementQuality: "Datakvalitet",
  goodsName: "Vara",
  accountNo: "Konto",
  comment: "Kommentar",
  specification: "Specifikation"
};

/**Form used for both purchased goods and services */
export default function PurchaseForm({
    type,
    initialData,
    isEditing,
    selectedPeriod,
    onSave,
    onCancel,
    isSaving = false,
    error = "",
    fieldErrors = {},
    suppliers,
    supplierLoadError,
}: Scope31FormProps) {
    //**Storing what the user types into the form */
    const [formData, setFormData] = useState<PurchaseFormData>(
        initialData ?? {...emptyForm}
    )
    const [localFieldErrors, setLocalFieldErrors] = useState<
        Record<string, string>
    >({});

    const supplierOptions = suppliers ?? [];
    const selectedSupplierExists = supplierOptions.some(
        (supplier) => supplier.id === formData.supplierId
    );
    const supplierSelectDisabled =
        isSaving || suppliers === null || supplierOptions.length === 0;
    const saveDisabled =
        isSaving || (type === "goods" && supplierSelectDisabled);

    // Match backend field names regardless of their first letter's casing.
    function getFieldError(field: string): string {
        if (localFieldErrors[field]) {
            return localFieldErrors[field];
        }

        const backendError = Object.entries(fieldErrors).find(
            ([key]) => key.toLowerCase() === field.toLowerCase()
        );

        if (backendError) {
            return backendError[1].join(" ");
        }

        return "";
    }

    // Keep the Bootstrap error style connected to the relevant field.
    function getFieldClass(field: string): string {
        if (getFieldError(field)) {
            return "form-control is-invalid";
        }

        return "form-control";
    }

    function showFieldError(field: string) {
        const message = getFieldError(field);

        if (!message) return null;

        return (
            <div
                id={`${field}-error`}
                className="invalid-feedback"
                role="alert"
            >
                {message}
            </div>
        );
    }

    //**update one form field when the user types or selects a value --- */
    function handleChange(field: keyof PurchaseFormData, value: string) {
        setFormData(previous => ({ ...previous, [field]: value }));

        let errorKey: string = field;
        if (field === "name") errorKey = "goodsName";
        if (field === "amount") errorKey = "value";

        setLocalFieldErrors(previousErrors => {
            const nextErrors = { ...previousErrors };
            delete nextErrors[errorKey];
            return nextErrors;
        });
    }

    //** Check the required fields and then send the values to Overview
    //  */
    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (saveDisabled) return;

        const errors: Record<string, string> = {};

        // Accept both Swedish decimal commas and decimal points.
        const normalizedAmount = formData.amount.trim().replace(",", ".");
        const amount = Number(normalizedAmount);
        const amountPattern = /^[+-]?(?:\d+(?:\.\d{0,2})?|\.\d{1,2})$/;

        if (type === "services" && !formData.name.trim()) {
            errors.goodsName = "Ange tjänstens namn.";
        }

        if (type === "goods" && !selectedSupplierExists) {
            errors.supplierId = "Välj en leverantör från listan.";
        }

        if (!normalizedAmount) {
            errors.value = "Ange beloppet i SEK.";
        } else if (
            !amountPattern.test(normalizedAmount) ||
            !Number.isFinite(amount)
        ) {
            errors.value = "Ange ett giltigt belopp med högst två decimaler.";
        } else if (type === "services" && amount < 0) {
            errors.value = "Beloppet för en tjänst får inte vara negativt.";
        }

        if (!formData.transactionDate) {
            errors.transactionDate = "Ange datum.";
        } else if (
            !formData.transactionDate.startsWith(selectedPeriod + "-")
        ) {
            // Check that the purchase date matches the selected reporting year.
            errors.transactionDate =
                "Datumet måste tillhöra den valda rapporteringsperioden.";
        }

        setLocalFieldErrors(errors);

        if (Object.keys(errors).length > 0) {
            return;
        }


        //**Sending form data to the parent component, which is Scope31Overview.tsx
        onSave({...formData, amount: normalizedAmount});
    }

    return (
        <section
            className="scope31__form-panel"
            aria-labelledby="purchase-form-heading"
        >
            {/**This section handles JSX */}
            <h2 id="purchase-form-heading" className="fs-4 fw-bold mb-2">
                {isEditing ? "Redigera" : "Lägg till"}{" "}
                {type === "goods" ? "vara" : "tjänst"}
            </h2>

            <p className="small text-secondary mb-4">
                Fält markerade med{" "}
                <span className="scope31__required" aria-hidden="true">*</span>
                {" "}är obligatoriska.
            </p>

            <form onSubmit={handleSubmit} noValidate>
                <div className="row g-3">
                    {/* Name of the good or service */}
                    <div className="col-12">
                        <label htmlFor="purchaseName" className="form-label">
                            {type === "goods" ? "Vara" : "Tjänst"}
                            {type === "services" && (
                                <span
                                    className="scope31__required ms-1"
                                    aria-hidden="true"
                                >
                                    *
                                </span>
                            )}
                        </label>

                        <input
                            id="purchaseName"
                            className={getFieldClass("goodsName")}
                            type="text"
                            value={formData.name}
                            required={type === "services"}
                            aria-invalid={Boolean(getFieldError("goodsName"))}
                            aria-describedby={
                                getFieldError("goodsName")
                                    ? "goodsName-error"
                                    : undefined
                            }
                            onChange={(event) =>
                                handleChange("name", event.target.value)
                            }
                        />

                        {showFieldError("goodsName")}
                    </div>

                    {type === "goods" && (
                        <div className="col-12">
                            <label htmlFor="supplierId" className="form-label">
                                Leverantör <span className="scope31__required" aria-hidden="true">*</span>
                            </label>
                            <select
                                id="supplierId"
                                className={getFieldError("supplierId") ? "form-select is-invalid" : "form-select"}
                                value={formData.supplierId}
                                onChange={(event) => handleChange("supplierId", event.target.value)}
                                disabled={supplierSelectDisabled}
                                required
                                aria-invalid={Boolean(getFieldError("supplierId"))}
                                aria-describedby={getFieldError("supplierId") ? "supplier-help supplierId-error" : "supplier-help"}
                            >
                                <option value="" disabled>
                                    Välj leverantör
                                </option>

                                {/* Keep the saved ID selected while the list loads. */}
                                {formData.supplierId && !selectedSupplierExists && (
                                    <option value={formData.supplierId} disabled>
                                        {suppliers === null
                                            ? "Befintlig leverantör"
                                            : "Befintlig leverantör saknas i listan"}
                                    </option>
                                )}

                                {supplierOptions.map((supplier) => (
                                    <option key={supplier.id} value={supplier.id}>
                                        {supplier.name}
                                    </option>
                                ))}
                            </select>
                            {showFieldError("supplierId")}

                            <div id="supplier-help" className="form-text">
                                {supplierLoadError ? (
                                    <p className="text-danger mb-0" role="alert">
                                        {supplierLoadError}
                                    </p>
                                ) : suppliers === null ? (
                                    <span role="status">Hämtar leverantörer…</span>
                                ) : supplierOptions.length === 0 ? (
                                    "Det finns inga leverantörer att välja."
                                ) : null}
                            </div>

                            {selectedSupplierExists && (
                                <SupplierAllocationPreview
                                    key={formData.supplierId}
                                    supplierId={formData.supplierId}
                                />
                            )}
                        </div>
                    )}

                    <div className="col-12 col-md-6">
                        <label htmlFor="accountNo" className="form-label">
                            Konto
                        </label>

                        <input
                            id="accountNo"
                            className={getFieldClass("accountNo")}
                            type="text"
                            value={formData.accountNo}
                            aria-invalid={Boolean(getFieldError("accountNo"))}
                            aria-describedby={
                                getFieldError("accountNo")
                                    ? "accountNo-error"
                                    : undefined
                            }
                            onChange={(event) =>
                                handleChange("accountNo", event.target.value)
                            }
                        />

                        {showFieldError("accountNo")}
                    </div>

                    <div className="col-12 col-md-6">
                        <label htmlFor="amount" className="form-label">
                            Belopp (SEK)
                            <span
                                className="scope31__required ms-1"
                                aria-hidden="true"
                            >
                                *
                            </span>
                        </label>

                        {/* A text field prevents the mouse wheel from changing the amount. */}
                        <input
                            id="amount"
                            className={getFieldClass("value")}
                            type="text"
                            inputMode="decimal"
                            value={formData.amount}
                            required
                            aria-invalid={Boolean(getFieldError("value"))}
                            aria-describedby={
                                getFieldError("value")
                                    ? "amount-help value-error"
                                    : "amount-help"
                            }
                            onChange={(event) =>
                                handleChange("amount", event.target.value)
                            }
                        />

                        {showFieldError("value")}

                        <p id="amount-help" className="form-text mb-0">
                            Ange belopp utan tusentalsavgränsare, till exempel 1250,50.
                        </p>
                    </div>

                    <div className="col-12 col-md-6">
                        <label htmlFor="transactionDate" className="form-label">
                            Datum
                            <span
                                className="scope31__required ms-1"
                                aria-hidden="true"
                            >
                                *
                            </span>
                        </label>

                        <input
                            id="transactionDate"
                            className={getFieldClass("transactionDate")}
                            type="date"
                            min={`${selectedPeriod}-01-01`}
                            max={`${selectedPeriod}-12-31`}
                            value={formData.transactionDate}
                            required
                            aria-invalid={Boolean(getFieldError("transactionDate"))}
                            aria-describedby={
                                getFieldError("transactionDate")
                                    ? "transactionDate-error"
                                    : undefined
                            }
                            onChange={(event) =>
                                handleChange("transactionDate", event.target.value)
                            }
                        />

                        {showFieldError("transactionDate")}
                    </div>

                    <div className="col-12 col-md-6">
                        <label htmlFor="measurementQuality" className="form-label">
                            Datakvalitet
                            <span
                                className="scope31__required ms-1"
                                aria-hidden="true"
                            >
                                *
                            </span>
                        </label>

                        <select
                            id="measurementQuality"
                            className={
                                getFieldError("measurementQuality")
                                    ? "form-select is-invalid"
                                    : "form-select"
                            }
                            value={formData.measurementQuality}
                            required
                            aria-invalid={Boolean(getFieldError("measurementQuality"))}
                            aria-describedby={
                                getFieldError("measurementQuality")
                                    ? "measurementQuality-error"
                                    : undefined
                            }
                            onChange={(event) =>
                                handleChange("measurementQuality", event.target.value)
                            }
                        >
                            <option value="measured">Uppmätt</option>
                            <option value="estimated">Uppskattat</option>
                        </select>

                        {showFieldError("measurementQuality")}
                    </div>

                    <div className="col-12">
                        <label htmlFor="comment" className="form-label">
                            Kommentar
                        </label>

                        <textarea
                            id="comment"
                            className={getFieldClass("comment")}
                            rows={4}
                            value={formData.comment}
                            aria-invalid={Boolean(getFieldError("comment"))}
                            aria-describedby={
                                getFieldError("comment")
                                    ? "comment-error"
                                    : undefined
                            }
                            onChange={(event) =>
                                handleChange("comment", event.target.value)
                            }
                        />

                        {showFieldError("comment")}
                    </div>
                </div>

                {Object.keys(localFieldErrors).length > 0 && (
                    <p className="alert alert-danger mt-3 mb-0" role="alert">
                        Rätta de markerade fälten och försök igen.
                    </p>
                )}

                {error && (
                    <p className="alert alert-danger mt-3 mb-0" role="alert">
                        {error}
                    </p>
                )}

                {/* Keep the backend's field errors and Swedish field labels. */}
                {Object.entries(fieldErrors)
                    .filter(([field]) => type !== "goods" || field.toLowerCase() !== "supplierid")
                    .map(([field, messages]) => (
                    <p
                        className="alert alert-danger mt-3 mb-0"
                        role="alert"
                        key={field}
                    >
                        {fieldLabels[
                            Object.keys(fieldLabels).find(
                                (key) => key.toLowerCase() === field.toLowerCase()
                            ) ?? ""
                        ] ?? "Uppgift"}: {messages.join(" ")}
                    </p>
                ))}

                <div className="d-flex flex-wrap gap-2 mt-4">
                    <button
                        type="submit"
                        className="btn scope31__primary d-inline-flex align-items-center gap-2"
                        disabled={saveDisabled}
                    >
                        <Save size={18} aria-hidden="true" />
                        {isSaving
                            ? "Sparar..."
                            : isEditing
                                ? "Spara ändringar"
                                : "Lägg till"}
                    </button>

                    <button
                        type="button"
                        className="btn scope31__secondary d-inline-flex align-items-center gap-2"
                        onClick={onCancel}
                        disabled={isSaving}
                    >
                        <X size={18} aria-hidden="true" />
                        Avbryt
                    </button>
                </div>
            </form>
        </section>
    );
}

/** Loads the allocation for the supplier selected in the form. */
function SupplierAllocationPreview({ supplierId }: { supplierId: string }) {
    const [result, setResult] = useState<
        { allocations: SupplierAllocation[] } | { error: string } | null
    >(null);

    useEffect(() => {
        const controller = new AbortController();

        async function loadAllocation() {
            try {
                const allocations = await getSupplierAllocation(supplierId, controller.signal);
                if (!controller.signal.aborted) setResult({ allocations });
            } catch (error) {
                if (controller.signal.aborted) return;

                setResult({
                    error: error instanceof Error
                        ? error.message
                        : "Kunde inte hämta kategorifördelningen.",
                });
            }
        }

        void loadAllocation();
        return () => controller.abort();
    }, [supplierId]);

    return (
        <section className="border rounded p-3 mt-2">
            <h3 className="h6">Leverantörens kategorifördelning</h3>

            {result === null ? (
                <p className="text-secondary mb-0" role="status">
                    Hämtar kategorifördelning…
                </p>
            ) : "error" in result ? (
                <p className="text-danger mb-0" role="alert">{result.error}</p>
            ) : (
                <SupplierAllocationList allocations={result.allocations} />
            )}
        </section>
    );
}
