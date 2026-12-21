import { useState } from "react";
import { Check, X } from "lucide-react";
import type { Material } from "../../types/soldProducts";

type Props = {
    materials: Material[];
    onSave: (material: Material, weightKg: number) => Promise<void>;
    onCancel: () => void;
};

function AddProductMaterial({ materials, onSave, onCancel }: Props) {
    const [selectedMaterialId, setSelectedMaterialId] = useState("");
    const [weight, setWeight] = useState("");
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const selectedMaterial = materials.find(
        (material) => material.id === selectedMaterialId
    );

    // Validates the selected material and weight.
    async function handleSubmit() {
        if (saving) return;

        if (!selectedMaterial) {
            setError("Välj ett material.");
            return;
        }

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
            await onSave(selectedMaterial, parsedWeight);
        } catch (error) {
            setError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte lägga till materialet. Försök igen."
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
            (event.target as HTMLElement).tagName === "INPUT"
        ) {
            event.preventDefault();
            void handleSubmit();
        }
    }

    return (
        <tr className="energy-sales-editing" onKeyDown={handleKeyDown}>
            <td>
                <select
                    aria-label="Material"
                    className="form-select form-select-sm energy-field"
                    value={selectedMaterialId}
                    disabled={saving}
                    autoFocus
                    onChange={(event) =>
                        setSelectedMaterialId(event.target.value)
                    }
                >
                    <option value="">Välj material</option>

                    {materials.map((material) => (
                        <option key={material.id} value={material.id}>
                            {material.name}
                        </option>
                    ))}
                </select>
            </td>

            <td>
                <input
                    type="number"
                    aria-label="Materialvikt i kg"
                    className="form-control form-control-sm energy-field energy-number-field text-end"
                    min="0"
                    step="any"
                    value={weight}
                    disabled={saving}
                    onChange={(event) => setWeight(event.target.value)}
                />
            </td>

            <td>{selectedMaterial?.treatmentName ?? "–"}</td>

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

export default AddProductMaterial;