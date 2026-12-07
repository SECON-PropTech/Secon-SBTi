import { useEffect, useRef, useState, type FormEvent } from "react";
import {
    getPurchaseCategories,
    getSupplierAllocation,
    saveSupplierAllocation,
    type SupplierAllocation,
    type SupplierOption,
} from "../../Services/suppliersService";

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

    const remainingPercentage = (1 - total) * 100;
    const remainingText = percent.format(Math.abs(remainingPercentage));

    function updateRow(id: string, change: Partial<Pick<DraftRow, "purchaseCategoryId" | "percentage">>) {
        setRows((current) => current.map((row) => row.id === id ? { ...row, ...change } : row));
        setSaveError("");
    }

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (saving.current || !categories?.length) return;

        if (allocations.some((item) => !item.purchaseCategoryId)) {
            setSaveError("Välj en kategori på varje rad.");
            return;
        }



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
        <form className="px-3 py-2" onSubmit={handleSubmit} noValidate>
            <h3 className="h5">Redigera leverantörens fördelning</h3>
            {supplierName && <p className="fw-semibold mb-1">{supplierName}</p>}
            <p>Ändringen gäller alla inköp från den här leverantören.</p>

            {loadError ? (
                <p role="alert" className="text-danger">{loadError}</p>
            ) : categories === null ? (
                <p role="status">Hämtar kategorier och fördelning…</p>
            ) : categories.length === 0 ? (
                <p>Det finns inga inköpskategorier att välja.</p>
            ) : (
                <>
                    {rows.map((row, index) => (
                        <div className="row g-2 align-items-end mb-3" key={row.id}>
                            <div className="col-12 col-md-5">
                                <label className="form-label" htmlFor={row.id + "-category"}>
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
                                        <option key={category.id} value={category.id}>{category.name}</option>
                                    ))}
                                </select>
                            </div>
                            <div className="col-8 col-md-3">
                                <label className="form-label" htmlFor={row.id + "-share"}>Andel (%)</label>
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
                            <div className="col-auto">
                                <button
                                    className="btn scope31__secondary"
                                    type="button"
                                    disabled={isSaving}
                                    aria-label={"Ta bort kategori " + (index + 1)}
                                    onClick={() => {
                                        setRows((current) => current.filter((item) => item.id !== row.id));
                                        setSaveError("");
                                    }}
                                >
                                    Ta bort
                                </button>
                            </div>
                        </div>
                    ))}
                    <button
                        className="btn scope31__secondary"
                        type="button"
                        disabled={isSaving || rows.length >= categories.length}
                        onClick={() => {
                            setRows((current) => [...current, newRow()]);
                            setSaveError("");
                        }}
                    >
                        Lägg till kategori
                    </button>
                    <p className="mt-3">

                        <strong>Totalt</strong> {percent.format(total * 100)} %
                        {remainingText !== "0" && (
                            <span className="ms-2">
                                {remainingPercentage > 0
                                    ? `, ${remainingText} % kvar att fördela`
                                    : `Minska med ${remainingText} procentenheter`}
                            </span>
                        )}
                    </p>
                </>
            )}

            {saveError && <p className="alert alert-danger" role="alert">{saveError}</p>}
            <div className="d-flex flex-wrap gap-2">
                <button className="btn scope31__primary" type="submit" disabled={isSaving || !categories?.length}>
                    {isSaving ? "Sparar…" : "Spara fördelning"}
                </button>
                <button className="btn scope31__secondary" type="button" disabled={isSaving} onClick={onCancel}>
                    Avbryt
                </button>
            </div>
        </form>
    );
}

