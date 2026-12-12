import type { KeyboardEvent } from "react";

import type { SupplierOption } from "../../Services/suppliersService";
import type { PurchaseFormData } from "../../types/purchases";

/** What Scope31Overview hands down to every field in the row. */
export type PurchaseEdit = {
    data: PurchaseFormData;
    setField: <K extends keyof PurchaseFormData>(field: K, value: PurchaseFormData[K]) => void;
    fieldError: (field: keyof PurchaseFormData) => string;
    canSave: boolean;
    save: () => void;
};

type FieldProps = {
    edit: PurchaseEdit;
    onCancel: () => void;
    disabled: boolean;
};

// There is no <form> around a table row, so Enter and Escape are handled per field.
function keyHandler(edit: PurchaseEdit, onCancel: () => void) {
    return (event: KeyboardEvent) => {
        if (event.nativeEvent.isComposing) { return; }

        if (event.key === "Enter") {
            event.preventDefault();
            edit.save();
        }

        if (event.key === "Escape") {
            event.preventDefault();
            onCancel();
        }
    };
}

function fieldClass(
    edit: PurchaseEdit,
    field: keyof PurchaseFormData,
    required: boolean,
    extra = ""
) {
    const names = ["scope31__row-field"];

    if (extra) { names.push(extra); }

    if (edit.fieldError(field)) {
        names.push("scope31__row-field-error");
    } else if (required && !String(edit.data[field]).trim()) {
        names.push("scope31__row-field-missing");
    }

    return names.join(" ");
}

function FieldError({ edit, field }: { edit: PurchaseEdit; field: keyof PurchaseFormData }) {
    const message = edit.fieldError(field);

    if (!message) { return null; }

    return <span className="scope31__row-error" role="alert">{message}</span>;
}

export function DateField({ edit, onCancel, disabled }: FieldProps) {
    return (
        <>
            <input
                type="date"
                aria-label="Datum"
                className={fieldClass(edit, "transactionDate", true)}
                value={edit.data.transactionDate}
                disabled={disabled}
                onChange={(event) => edit.setField("transactionDate", event.target.value)}
                onKeyDown={keyHandler(edit, onCancel)}
            />
            <FieldError edit={edit} field="transactionDate" />
        </>
    );
}

export function NameField({ edit, onCancel, disabled, required }: FieldProps & { required: boolean }) {
    return (
        <>
            <input
                type="text"
                aria-label={required ? "Tjänst" : "Vara"}
                placeholder={required ? "Saknas" : "Valfritt"}
                className={fieldClass(edit, "name", required)}
                value={edit.data.name}
                disabled={disabled}
                autoFocus
                onChange={(event) => edit.setField("name", event.target.value)}
                onKeyDown={keyHandler(edit, onCancel)}
            />
            <FieldError edit={edit} field="name" />
        </>
    );
}

export function SupplierField({ edit, onCancel, disabled, suppliers }: FieldProps & { suppliers: SupplierOption[] | null }) {
    return (
        <>
            <select
                aria-label="Leverantör"
                className={fieldClass(edit, "supplierId", true)}
                value={edit.data.supplierId}
                disabled={disabled || suppliers === null}
                onChange={(event) => edit.setField("supplierId", event.target.value)}
                onKeyDown={keyHandler(edit, onCancel)}
            >
                <option value="" disabled>
                    {suppliers === null ? "Hämtar..." : "Saknas"}
                </option>

                {(suppliers ?? []).map((supplier) => (
                    <option key={supplier.id} value={supplier.id}>{supplier.name}</option>
                ))}
            </select>
            <FieldError edit={edit} field="supplierId" />
        </>
    );
}

export function AccountField({ edit, onCancel, disabled }: FieldProps) {
    return (
        <>
            <input
                type="text"
                aria-label="Konto"
                placeholder="Saknas"
                className={fieldClass(edit, "accountNo", true, "scope31__row-field-account")}
                value={edit.data.accountNo}
                disabled={disabled}
                onChange={(event) => edit.setField("accountNo", event.target.value)}
                onKeyDown={keyHandler(edit, onCancel)}
            />
            <FieldError edit={edit} field="accountNo" />
        </>
    );
}

export function AmountField({ edit, onCancel, disabled }: FieldProps) {
    return (
        <>
            <input
                type="text"
                inputMode="decimal"
                aria-label="Belopp"
                placeholder="Saknas"
                className={fieldClass(edit, "amount", true, "scope31__row-field-amount")}
                value={edit.data.amount}
                disabled={disabled}
                onChange={(event) => edit.setField("amount", event.target.value)}
                onKeyDown={keyHandler(edit, onCancel)}
            />
            <FieldError edit={edit} field="amount" />
        </>
    );
}

export function QualitySwitch({ edit, disabled }: { edit: PurchaseEdit; disabled: boolean }) {
    const isMeasured = edit.data.measurementQuality === "measured";

    return (
        <div className="scope31__quality-switch" role="group" aria-label="Datakvalitet">
            <button
                type="button"
                aria-pressed={isMeasured}
                disabled={disabled}
                className={isMeasured
                    ? "scope31__pill scope31__pill-green"
                    : "scope31__pill scope31__pill-off"}
                onClick={() => edit.setField("measurementQuality", "measured")}
            >
                Verifierad
            </button>

            <button
                type="button"
                aria-pressed={!isMeasured}
                disabled={disabled}
                className={isMeasured
                    ? "scope31__pill scope31__pill-off"
                    : "scope31__pill"}
                onClick={() => edit.setField("measurementQuality", "estimated")}
            >
                Uppskattad
            </button>
        </div>
    );
}

export function CommentField({ edit, onCancel, disabled }: FieldProps) {
    return (
        <input
            type="text"
            aria-label="Kommentar"
            placeholder="Valfritt"
            className="scope31__row-field scope31__row-field-wide"
            value={edit.data.comment}
            disabled={disabled}
            onChange={(event) => edit.setField("comment", event.target.value)}
            onKeyDown={keyHandler(edit, onCancel)}
        />
    );
}
