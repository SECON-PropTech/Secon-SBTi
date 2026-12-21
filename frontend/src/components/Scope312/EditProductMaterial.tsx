import { useState } from "react";
import { Check, X } from "lucide-react";
import type {
    ProductMaterial,
    UpdateProductMaterialWeight,
} from "../../types/soldProducts";

type Props = {
    material: ProductMaterial;
    onSave: (data: UpdateProductMaterialWeight) => Promise<void>;
    onCancel: () => void;
};

function EditProductMaterial({ material, onSave, onCancel }: Props) {
    const [weight, setWeight] = useState(String(material.weightKg));
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState<string | null>(null);

    // Validates the weight and sends the updated value to the parent.
    async function handleSubmit() {
        if (saving) return;

        const parsedWeight = Number(weight);

        if (
            weight.trim() === "" ||
            !Number.isFinite(parsedWeight) ||
            parsedWeight < 0
        ) {
            setError("Ange en giltig vikt på minst 0 kg.");
            return;
        }

        setSaving(true);
        setError(null);

        try {
            await onSave({
                weightKg: parsedWeight,
            });
        } catch (error) {
            setError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte spara materialvikten. Försök igen."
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
            <td>{material.materialName}</td>

            <td>
                <input
                    type="number"
                    aria-label="Materialvikt i kg"
                    className="form-control form-control-sm energy-field energy-number-field text-end"
                    min="0"
                    step="any"
                    value={weight}
                    disabled={saving}
                    autoFocus
                    onFocus={(event) => event.target.select()}
                    onChange={(event) => setWeight(event.target.value)}
                />
            </td>

            <td>{material.treatmentName}</td>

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

export default EditProductMaterial;