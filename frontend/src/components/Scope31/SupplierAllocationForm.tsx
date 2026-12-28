import { useEffect, useRef, useState, type FormEvent } from "react";
import { Trash2 } from "lucide-react";

import {
    getPurchaseCategories,
    getSupplierAllocation,
    saveSupplierAllocation,
    type SupplierAllocation,
    type SupplierOption,
} from "../../Services/suppliersService";
import AddButton from "../Scope311/AddButton";

type DraftRow = {
    id: string;
    purchaseCategoryId: string;
    percentage: string;
};

type Props = {
    supplierId: string;
    supplierName?: string;
    onCancel: () => void;
    onSaved: (allocations: SupplierAllocation[]) => void;
};

const percent = new Intl.NumberFormat("sv-SE", { maximumFractionDigits: 12 });

function newRow(): DraftRow {
    return { id: crypto.randomUUID(), purchaseCategoryId: "", percentage: "" };
}

function readPercentage(value: string) {
    const normalized = value.trim().replace(",", ".");
    if (!/^\d+(?:\.\d+)?$/.test(normalized)) return NaN;

    // Shift the decimal point without dividing a rounded floating-point value.
    return Number(normalized + "e-2");
}

export default function SupplierAllocationForm({
    supplierId,
    supplierName,
    onCancel,
    onSaved,
}: Props) {
    const [categories, setCategories] = useState<SupplierOption[] | null>(null);
    const [rows, setRows] = useState<DraftRow[]>([]);
    const [loadError, setLoadError] = useState("");
    const [saveError, setSaveError] = useState("");
    const [isSaving, setIsSaving] = useState(false);
    const saving = useRef(false);

    useEffect(() => {
        const controller = new AbortController();

        async function load() {
            try {
                const [options, allocations] = await Promise.all([
                    getPurchaseCategories(controller.signal),
                    getSupplierAllocation(supplierId, controller.signal),
                ]);
                if (controller.signal.aborted) return;

                setRows(allocations.length ? allocations.map((allocation) => ({
                    id: allocation.purchaseCategoryId,
                    purchaseCategoryId: allocation.purchaseCategoryId,
                    percentage: String(Number((allocation.share * 100).toPrecision(15))),
                })) : [newRow()]);
                setCategories(options);
            } catch (error) {
                if (controller.signal.aborted) return;
                setLoadError(error instanceof Error ? error.message : "Kunde inte hämta fördelningen.");
            }
        }

        void load();
        return () => controller.abort();
    }, [supplierId]);

    const allocations = rows.map((row) => ({
        purchaseCategoryId: row.purchaseCategoryId,
        share: readPercentage(row.percentage),
    }));

    const total = allocations.reduce((sum, item) =>
        sum + (Number.isFinite(item.share) ? item.share : 0), 0);


    const difference = (1 - total) * 100;
    const differenceText = percent.format(Math.abs(difference));

    // Every row needs a category and a positive share, and they must add up to 100 %.
    const isValid =
        rows.length > 0 &&
        allocations.every((item) => item.purchaseCategoryId && item.share > 0) &&
        Math.abs(total - 1) < 1e-9;

    function updateRow(id: string, change: Partial<Pick<DraftRow, "purchaseCategoryId" | "percentage">>) {
        setRows((current) => current.map((row) => row.id === id ? { ...row, ...change } : row));
        setSaveError("");
    }

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (saving.current || !categories?.length || !isValid) return;

        saving.current = true;
        setIsSaving(true);
        setSaveError("");

        try {
            const saved = await saveSupplierAllocation(supplierId, allocations);
            onSaved(saved);
        } catch (error) {
            setSaveError(error instanceof Error ? error.message : "Kunde inte spara fördelningen.");
        } finally {
            saving.current = false;
            setIsSaving(false);
        }
    }

    return (
        <form className="scope31__allocation-form" onSubmit={handleSubmit} noValidate>
            <p className="fw-semibold mb-1">Redigera leverantörens fördelning</p>
            {supplierName && <p className="mb-1">{supplierName}</p>}
            <p className="small text-secondary mb-3">
                Ändringen gäller alla inköp från den här leverantören.
            </p>

            {loadError ? (
                <div className="alert alert-danger" role="alert">{loadError}</div>
            ) : categories === null ? (
                <p className="text-secondary" role="status">Hämtar kategorier och fördelning…</p>
            ) : categories.length === 0 ? (
                <p className="text-secondary">Det finns inga inköpskategorier att välja.</p>
            ) : (
                <>
                    {rows.map((row, index) => (
                        <div className="scope31__allocation-row" key={row.id}>
                            <div>
                                <label className="scope31__allocation-label" htmlFor={row.id + "-category"}>
                                    Kategori {index + 1}
                                </label>
                                <select
                                    className="form-select"
                                    id={row.id + "-category"}
                                    value={row.purchaseCategoryId}
                                    disabled={isSaving}
                                    onChange={(event) => updateRow(row.id, {
                                        purchaseCategoryId: event.target.value,
                                    })}
                                >
                                    <option value="">Välj kategori</option>
                                    {categories.map((category) => (
                                        <option
                                            key={category.id}
                                            value={category.id}
                                            disabled={rows.some((other) =>
                                                other.id !== row.id && other.purchaseCategoryId === category.id
                                            )}
                                        >
                                            {category.name}
                                        </option>
                                    ))}
                                </select>
                            </div>

                            <div>
                                <label className="scope31__allocation-label" htmlFor={row.id + "-share"}>
                                    Andel (%)
                                </label>
                                <input
                                    className="form-control"
                                    id={row.id + "-share"}
                                    inputMode="decimal"
                                    value={row.percentage}
                                    disabled={isSaving}
                                    onChange={(event) => updateRow(row.id, {
                                        percentage: event.target.value,
                                    })}
                                />
                            </div>

                            <button
                                className="scope31__icon-button"
                                type="button"
                                disabled={isSaving}
                                aria-label={"Ta bort kategori " + (index + 1)}
                                onClick={() => {
                                    setRows((current) => current.filter((item) => item.id !== row.id));
                                    setSaveError("");
                                }}
                            >
                                <Trash2 size={16} aria-hidden="true" />
                            </button>
                        </div>
                    ))}

                    <AddButton
                        text="Lägg till kategori"
                        onClick={() => {
                            if (isSaving || rows.length >= categories.length) return;
                            setRows((current) => [...current, newRow()]);
                            setSaveError("");
                        }}
                    />

                    <p className={isValid ? "mt-3 mb-1 scope31__allocation-sum-valid" : "mt-3 mb-1 scope31__allocation-sum-invalid"} aria-live="polite">
                        <strong>Totalt</strong> {percent.format(total * 100)} %
                        {Number.isFinite(difference) && differenceText !== "0" && (
                            <span className="ms-2">
                                {difference > 0
                                    ? differenceText + " % kvar att fördela"
                                    : "Minska med " + differenceText + " procentenheter"}
                            </span>
                        )}
                    </p>

                    {!isValid && (
                        <p className="small text-secondary mb-3">
                            Välj kategorier med positiva andelar som tillsammans blir 100 %.
                        </p>
                    )}
                </>
            )}

            {saveError && <div className="alert alert-danger" role="alert">{saveError}</div>}

            <div className="d-flex flex-wrap gap-2 mt-3">
                <button
                    className="btn scope31__primary"
                    type="submit"
                    disabled={isSaving || !categories?.length || !isValid}
                >
                    {isSaving ? "Sparar…" : "Spara fördelning"}
                </button>

                <button className="btn scope31__secondary" type="button" disabled={isSaving} onClick={onCancel}>
                    Avbryt
                </button>
            </div>
        </form>
    );
}
