import { useState, useEffect } from "react";
import { ChevronRight, Info, TriangleAlert, Pencil } from "lucide-react";

import type {
    SoldProducts,
    ProductMaterial,
    ProductPeriodEntry,
    UpdateProductPeriodEntry,
} from "../../types/soldProducts";

import ProductDetails from "./ProductDetails";

// Data and functions passed from Table to FoldOutRow.
type Props = {
    product: SoldProducts;
    materials: ProductMaterial[];
    entries: ProductPeriodEntry[];
    quantity: number;
    weightPerUnit: number;
    totalWeight: number;
    isOpen: boolean;
    onToggle: () => void;
    onOpen: () => void;
    onEntryUpdated: (
        entryId: string,
        data: UpdateProductPeriodEntry
    ) => void;
}

const formatNumber = (value: number) =>
    new Intl.NumberFormat("sv-SE", {
        maximumFractionDigits: 2,
    }).format(value);

// Makes a product-row clickable and makes the row fold out into a detailed view.
function FoldOutRow({
    product,
    materials,
    entries,
    quantity,
    weightPerUnit,
    totalWeight,
    isOpen,
    onToggle,
    onOpen,
    onEntryUpdated,

}: Props) {
    // Check if the product is missing its group or material information.
    const missingGroup = product.groupId === null;
    const missingMaterials = materials.length === 0;

    // Tracks which period entry is currently being edited.
    const [editingEntryId, setEditingEntryId] = useState<string | null>(null);

    // Opens the product details and starts editing if there is only one entry.
    function handleEdit() {
        onOpen();

        if (entries.length === 1) {
            setEditingEntryId(entries[0].id);
        }
    }

    // Resets editing when the product row is closed.
    useEffect(() => {
        if (!isOpen) {
            setEditingEntryId(null);
        }
    }, [isOpen]);

    return (
        <>
            <tr
                className={
                    isOpen
                        ? "energy-row energy-row-open"
                        : "energy-row"
                }
                onClick={() => {
                    if (isOpen) {
                        setEditingEntryId(null);
                    }

                    onToggle();
                }}
                style={{ cursor: "pointer" }}
            >
                <td className="energy-chevron-cell">
                    <ChevronRight
                        size={18}
                        className="energy-chevron"
                    />
                </td>

                <td>
                    {/* Alert warning pops up if product-group is missing */}
                    <div className="fw-semibold d-flex align-items-center gap-1">
                        {missingGroup && (
                            <Info
                                size={16}
                                className="text-secondary"
                                aria-label="Saknar produktgrupp"
                            />
                        )}

                        {product.name}
                    </div>

                    {product.articleNo !== null && (
                        <div className="small text-secondary">
                            {product.articleNo}
                        </div>
                    )}
                </td>

                <td>
                    {missingGroup ? (
                        <span className="energy-missing-text">
                            Saknar produktgrupp
                        </span>
                    ) : (
                        product.groupName ?? "Okänd grupp"
                    )}
                </td>

                <td className="text-end">
                    {formatNumber(quantity)}
                </td>
                {/* Alert warning pops up if material and weight is missing */}
                <td className="text-end">
                    {missingMaterials ? (
                        <TriangleAlert
                            size={18}
                            className="energy-warning-icon"
                            aria-label="Saknar materialuppgifter"
                        />
                    ) : (
                        formatNumber(weightPerUnit)
                    )}
                </td>

                <td className="text-end fw-semibold">
                    {missingMaterials ? (
                        <span className="text-secondary">–</span>
                    ) : (
                        formatNumber(totalWeight)
                    )}
                </td>
                <td className="text-end">
                    <button
                        type="button"
                        aria-label="Redigera periodposter"
                        className="btn btn-sm energy-edit-button"
                        disabled={entries.length === 0}
                        onClick={(event) => {
                            event.stopPropagation();
                            handleEdit();
                        }}
                    >
                        <Pencil size={16} />
                    </button>
                </td>
            </tr>
            {/* ProductDetails only shows if the FoldOutRow is clicked */}
            {isOpen && (
                <tr className="energy-details-row">
                    <td></td>
                    <td colSpan={6}>
                        <ProductDetails
                            product={product}
                            materials={materials}
                            entries={entries}
                            quantity={quantity}
                            weightPerUnit={weightPerUnit}
                            totalWeight={totalWeight}
                            onEntryUpdated={onEntryUpdated}
                            editingEntryId={editingEntryId}
                            setEditingEntryId={setEditingEntryId}
                        />
                    </td>
                </tr>
            )}
        </>
    );
}

export default FoldOutRow;