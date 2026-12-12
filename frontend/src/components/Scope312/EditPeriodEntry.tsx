import { useState } from "react";
import { Check, X } from "lucide-react";
import type {
    ProductPeriodEntry,
    UpdateProductPeriodEntry,
} from "../../types/soldProducts";

type Props = {
    entry: ProductPeriodEntry;
    onSave: (data: UpdateProductPeriodEntry) => Promise<void>;
    onCancel: () => void;
};

function EditPeriodEntry({ entry, onSave, onCancel }: Props) {
    const [date, setDate] = useState(entry.date);
    const [quantity, setQuantity] = useState(String(entry.quantity));
    const [measurementQuality, setMeasurementQuality] = useState(
        entry.measurementQuality
    );
    const [comment, setComment] = useState(entry.comment ?? "");
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState<string | null>(null);

    // Validates the form and sends the updated values to the parent.
    async function handleSubmit() {
        if (saving) return;

        const parsedQuantity = Number(quantity);

        if (
            quantity.trim() === "" ||
            !Number.isFinite(parsedQuantity) ||
            parsedQuantity < 0 ||
            parsedQuantity > 1_000_000_000
        ) {
            setError("Ange ett antal mellan 0 och 1 000 000 000.");
            return;
        }

        if (
            !date ||
            Number(date.slice(0, 4)) < 2000 ||
            Number(date.slice(0, 4)) > 2100
        ) {
            setError("Ange ett datum med ett år mellan 2000 och 2100.");
            return;
        }

        setSaving(true);
        setError(null);

        try {
            await onSave({
                date,
                quantity: parsedQuantity,
                measurementQuality,
                comment: comment.trim() || null,
            });
        } catch (error: unknown) {
            setError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte spara ändringarna. Försök igen."
            );
        } finally {
            setSaving(false);
        }
    }

    // Enter saves, Escape cancels.
    function handleKeyDown(event: React.KeyboardEvent) {
        if (saving) return;

        if (event.key === "Escape") {
            event.preventDefault();
            onCancel();
        }

        if (
            event.key === "Enter" &&
            (event.target as HTMLElement).tagName !== "BUTTON"
        ) {
            event.preventDefault();
            void handleSubmit();
        }
    }

    return (
        <tr className="energy-sales-editing" onKeyDown={handleKeyDown}>
            <td>
                <input
                    type="date"
                    aria-label="Datum"
                    className="form-control form-control-sm energy-field energy-sales-date-field"
                    min="2000-01-01"
                    max="2100-12-31"
                    value={date}
                    disabled={saving}
                    onChange={(event) => setDate(event.target.value)}
                />
            </td>

            <td>
                <input
                    type="number"
                    aria-label="Antal"
                    className="form-control form-control-sm energy-field energy-number-field text-end"
                    min="0"
                    max="1000000000"
                    step="any"
                    value={quantity}
                    disabled={saving}
                    autoFocus
                    onFocus={(event) => event.target.select()}
                    onChange={(event) => setQuantity(event.target.value)}
                />
            </td>

            <td>
                <select
                    aria-label="Mätkvalitet"
                    className="form-select form-select-sm energy-field"
                    value={measurementQuality}
                    disabled={saving}
                    onChange={(event) =>
                        setMeasurementQuality(
                            event.target.value as "measured" | "estimated"
                        )
                    }
                >
                    <option value="measured">Uppmätt</option>
                    <option value="estimated">Uppskattad</option>
                </select>
            </td>

            <td>
                <input
                    type="text"
                    aria-label="Kommentar"
                    className="form-control form-control-sm energy-field"
                    value={comment}
                    placeholder="Valfritt"
                    disabled={saving}
                    onChange={(event) => setComment(event.target.value)}
                />
            </td>

            <td className="text-end text-nowrap">
                <button
                    type="button"
                    aria-label="Avbryt"
                    className="btn btn-sm energy-edit-button"
                    onClick={onCancel}
                    disabled={saving}
                >
                    <X size={16} />
                </button>

                <button
                    type="button"
                    className="btn btn-sm energy-save-button d-inline-flex align-items-center gap-1"
                    onClick={handleSubmit}
                    disabled={saving}
                >
                    <Check size={16} />
                    {saving ? "Sparar..." : "Spara"}
                </button>

                {error && (
                    <div
                        className="small text-danger mt-1 text-wrap"
                        role="alert"
                    >
                        {error}
                    </div>
                )}
            </td>
        </tr>
    );
}

export default EditPeriodEntry;