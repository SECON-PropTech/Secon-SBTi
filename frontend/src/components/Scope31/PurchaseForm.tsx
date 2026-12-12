import { useEffect, useState } from "react";
import {
    getSupplierAllocation,
    type SupplierAllocation,
    type SupplierOption,
} from "../../Services/suppliersService";
import SupplierAllocationList from "./SupplierAllocationList";
import type { FormEvent, KeyboardEvent, ReactNode } from "react";
import type {PurchaseFormData, PurchaseType } from "../../types/purchases";
import {Save, X} from "lucide-react";
import { formatDate, formatNumber } from "../../utils/format";
import type { DemoPurchase } from "../../types/purchases";

/**Information that the form gets from Scope31Overview --- */
type Scope31FormProps = {
    fieldErrors?: Record<string, string[]>;
    details?: {
        purchase: DemoPurchase;
        canEditAllocation: boolean;
        onEditAllocation: () => void;
    };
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
    details,
}: Scope31FormProps) {
    //**Storing what the user types into the form */
    const [formData, setFormData] = useState<PurchaseFormData>(
        initialData ?? {...emptyForm}
    )
    const [localFieldErrors, setLocalFieldErrors] = useState<
        Record<string, string>
    >({});

    const [wasEditing, setWasEditing] = useState(isEditing);

    // Every edit starts from the saved data. Keep the detail view mounted.
    if (details && wasEditing !== isEditing) {
        setWasEditing(isEditing);
        if (isEditing) {
            setFormData(details.purchase.data);
            setLocalFieldErrors({});
        }
    }

    const readOnly = details !== undefined && !isEditing;
    const showMissingFields = details !== undefined && isEditing;
    const missingSupplier = showMissingFields && !formData.supplierId;
    const missingAmount = showMissingFields && !formData.amount.trim();
    const missingDate = showMissingFields && !formData.transactionDate;
    const savedData = details?.purchase.data ?? emptyForm;
    const isQuantity = details?.purchase.unit === "st";
    const savedSupplierName = suppliers?.find(
        (supplier) => supplier.id === savedData.supplierId
    )?.name ?? (suppliers === null ? "–" : "Okänd leverantör");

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

    //* Shortcut during editing *//
    function handleEditKeyDown(event: KeyboardEvent<HTMLFormElement>) {
        if (!details || !isEditing || isSaving || event.nativeEvent.isComposing) {
            return;
        }

        if (event.key === "Escape") {
            event.preventDefault();
            onCancel();
            return;
            
        }

        if (event.key === "Enter" && event.target instanceof HTMLInputElement) {
            event.preventDefault();

            if (!saveDisabled) {
                event.currentTarget.requestSubmit();
            }
        }
    }


    //** Check the required fields and then send the values to Overview
    //  */
    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (readOnly || saveDisabled) return;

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

    const fields = (
        <div className={details ? "row g-3 scope31__inline-fields" : "row g-3"}>
            {/* Name of the good or service */}
            <div className={details ? "col-12 col-md-6" : "col-12"}>
                <label htmlFor={readOnly ? undefined : "purchaseName"} className="form-label">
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

                {readOnly ? (
                    <PurchaseReadValue>{savedData.name.trim() || <span className="text-secondary">Saknar vara</span>}</PurchaseReadValue>
                ) : (
                    <>
                        <input
                            id="purchaseName"
                            autoFocus={Boolean(details && isEditing)}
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
                    </>
                )}
            </div>

            {type === "goods" && (
                <div className={details ? "col-12 col-md-6" : "col-12"}>
                    <label htmlFor={readOnly ? undefined : "supplierId"} className="form-label">
                        Leverantör {!readOnly && <span className="scope31__required" aria-hidden="true">*</span>}
                    </label>

                    {readOnly ? (
                        <PurchaseReadValue>{savedSupplierName}</PurchaseReadValue>
                    ) : (
                        <>
                            <select
                                id="supplierId"
                                className={`form-select${getFieldError("supplierId") ? " is-invalid" : ""}${missingSupplier ? " scope31__field-missing" : ""}`}
                                value={formData.supplierId}
                                onChange={(event) => handleChange("supplierId", event.target.value)}
                                disabled={supplierSelectDisabled}
                                required
                                aria-invalid={Boolean(getFieldError("supplierId"))}
                                aria-describedby={getFieldError("supplierId") ? "supplier-help supplierId-error" : "supplier-help"}
                            >
                                <option value="" disabled>
                                    {missingSupplier ? "Saknas" : "Välj leverantör"}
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

                            {!details && selectedSupplierExists && (
                                <SupplierAllocationPreview
                                    key={formData.supplierId}
                                    supplierId={formData.supplierId}
                                />
                            )}
                        </>
                    )}
                </div>
            )}

            <div className="col-12 col-md-6">
                <label htmlFor={readOnly ? undefined : "accountNo"} className="form-label">
                    Konto
                </label>

                {readOnly ? (
                    <PurchaseReadValue>{savedData.accountNo || "–"}</PurchaseReadValue>
                ) : (
                    <>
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
                    </>
                )}
            </div>

            <div className="col-12 col-md-6">
                <label htmlFor={readOnly ? undefined : "amount"} className="form-label">
                    {isQuantity ? "Antal" : "Belopp (SEK)"}
                    {!readOnly && <span
                        className="scope31__required ms-1"
                        aria-hidden="true"
                    >
                        *
                    </span>}
                </label>

                {readOnly ? (
                    <PurchaseReadValue>{formatNumber(Number(savedData.amount)) + (isQuantity ? " st" : " SEK")}</PurchaseReadValue>
                ) : (
                    <>
                        {/* A text field prevents the mouse wheel from changing the amount. */}
                        <input
                            id="amount"
                            className={`${getFieldClass("value")}${missingAmount ? " scope31__field-missing" : ""}`}
                            placeholder={missingAmount ? "Saknas" : undefined}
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

                        <p id="amount-help" className={details ? "visually-hidden" : "form-text mb-0"}>
                            Ange belopp utan tusentalsavgränsare, till exempel 1250,50.
                        </p>
                    </>
                )}
            </div>

            <div className="col-12 col-md-6">
                <label htmlFor={readOnly ? undefined : "transactionDate"} className="form-label">
                    Datum
                    {!readOnly && <span
                        className="scope31__required ms-1"
                        aria-hidden="true"
                    >
                        *
                    </span>}
                </label>

                {readOnly ? (
                    <PurchaseReadValue>{formatDate(savedData.transactionDate)}</PurchaseReadValue>
                ) : (
                    <>
                        <input
                            id="transactionDate"
                            className={`${getFieldClass("transactionDate")}${missingDate ? " scope31__field-missing" : ""}`}
                            type="date"
                            min={`${selectedPeriod}-01-01`}
                            max={`${selectedPeriod}-12-31`}
                            value={formData.transactionDate}
                            required
                            aria-invalid={Boolean(getFieldError("transactionDate"))}
                            aria-describedby={
                                getFieldError("transactionDate")
                                    ? "transactionDate-error"
                                    : missingDate ? "transactionDate-missing" : undefined
                            }
                            onChange={(event) =>
                                handleChange("transactionDate", event.target.value)
                            }
                        />

                        {showFieldError("transactionDate")}
                        {missingDate && !getFieldError("transactionDate") && (
                            <p id="transactionDate-missing" className="form-text text-warning-emphasis mb-0">
                                Saknas
                            </p>
                        )}
                    </>
                )}
            </div>

            <div className="col-12 col-md-6">
                <label htmlFor={readOnly ? undefined : "measurementQuality"} className="form-label">
                    Datakvalitet
                    {!readOnly && <span
                        className="scope31__required ms-1"
                        aria-hidden="true"
                    >
                        *
                    </span>}
                </label>

                {readOnly ? (
                    <PurchaseReadValue>{savedData.measurementQuality === "measured" ? "Verifierat" : "Uppskattat"}</PurchaseReadValue>
                ) : (
                    <>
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
                            <option value="measured">Verifierat</option>
                            <option value="estimated">Uppskattat</option>
                        </select>

                        {showFieldError("measurementQuality")}
                    </>
                )}
            </div>

            <div className="col-12">
                <label htmlFor={readOnly ? undefined : "comment"} className="form-label">
                    Kommentar
                </label>

                {readOnly ? (
                    <PurchaseReadValue comment>{savedData.comment.trim() || "Ingen kommentar"}</PurchaseReadValue>
                ) : (
                    <>
                        <textarea
                            id="comment"
                            className={getFieldClass("comment")}
                            rows={details ? 2 : 4}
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
                    </>
                )}
            </div>
        </div>
    );

    return (
        <section
            className="scope31__form-panel"
            aria-labelledby="purchase-form-heading"
        >
            {/**This section handles JSX */}
            <h2 id="purchase-form-heading" className={details ? "visually-hidden" : "fs-4 fw-bold mb-2"}>
                {details
                    ? isEditing ? "Redigera vara" : "Inköpsdetaljer"
                    : `${isEditing ? "Redigera" : "Lägg till"} ${type === "goods" ? "vara" : "tjänst"}`}
            </h2>

            {!details && (
                <p className="small text-secondary mb-4">
                    Fält markerade med{" "}
                    <span className="scope31__required" aria-hidden="true">*</span>
                    {" "}är obligatoriska.
                </p>
            )}

            <form onSubmit={handleSubmit} onKeyDown={handleEditKeyDown} noValidate>
                {details ? (
                    <div className="row g-3">
                        <section className="col-12 col-md-8">
                            <h3 className="h6">Inköpsuppgifter</h3>
                            {fields}
                        </section>
                        <section className="col-12 col-md-4">
                            <h3 className="h6">Leverantörens kategorifördelning</h3>
                            {readOnly || formData.supplierId === savedData.supplierId ? (
                                <SupplierAllocationList allocations={details.purchase.categories ?? []} />
                            ) : selectedSupplierExists ? (
                                <SupplierAllocationPreview
                                    key={formData.supplierId}
                                    supplierId={formData.supplierId}
                                    showHeading={false}
                                />
                            ) : (
                                <p className="text-secondary mb-0">Välj en leverantör för att se fördelningen.</p>
                            )}
                            {readOnly && (
                                <button
                                    type="button"
                                    className="btn scope31__secondary mt-3"
                                    disabled={!details.canEditAllocation}
                                    onClick={details.onEditAllocation}
                                >
                                    Redigera leverantörens fördelning
                                </button>
                            )}
                        </section>
                    </div>
                ) : (
                    fields
                )}

                {!readOnly && (
                    <>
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

                        {details && isEditing && (
                            <p className="small text-secondary mt-3 mb-0">
                                Enter (spara från ett inmatningsfält) / Esc (avbryt)
                            </p>
                        )}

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
                    </>
                )}
            </form>
        </section>
    );
}

function PurchaseReadValue({ children, comment = false }: { children: ReactNode; comment?: boolean }) {
    return (
        <div className={comment ? "scope31__read-value scope31__read-value--comment" : "scope31__read-value"}>
            {children}
        </div>
    );
}

/** Loads the allocation for the supplier selected in the form. */
function SupplierAllocationPreview({
    supplierId,
    showHeading = true,
}: {
    supplierId: string;
    showHeading?: boolean;
}) {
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
        <div className={showHeading ? "border rounded p-3 mt-2" : undefined}>
            {showHeading && <h3 className="h6">Leverantörens kategorifördelning</h3>}

            {result === null ? (
                <p className="text-secondary mb-0" role="status">
                    Hämtar kategorifördelning…
                </p>
            ) : "error" in result ? (
                <p className="text-danger mb-0" role="alert">{result.error}</p>
            ) : (
                <SupplierAllocationList allocations={result.allocations} />
            )}
        </div>
    );
}
