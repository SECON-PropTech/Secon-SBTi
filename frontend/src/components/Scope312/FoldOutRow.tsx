import { useState } from "react";
import { ChevronRight, Info, TriangleAlert, Pencil, Check, X } from "lucide-react";

import AddButton from "../Scope311/AddButton";
import { updateProductGroup } from "../../Services/soldProductsService";

import type {
    SoldProducts,
    ProductMaterial,
    ProductPeriodEntry,
    UpdateProductPeriodEntry,
    ProductGroup,
} from "../../types/soldProducts";

import ProductDetails from "./ProductDetails";

// Data and functions passed from Table to FoldOutRow.
type Props = {
    product: SoldProducts;
    materials: ProductMaterial[];
    onMaterialUpdated: ( productId: string, materialId: string, weightKg: number ) => void;
    onMaterialAdded: ( productId: string, material: ProductMaterial ) => void;
    onMaterialDeleted: (productId: string, materialId: string) => void;
    entries: ProductPeriodEntry[];
    quantity: number;
    weightPerUnit: number;
    totalWeight: number;
    isOpen: boolean;
    onToggle: () => void;
    onOpen: () => void;
    onEntryUpdated: ( entryId: string, data: UpdateProductPeriodEntry ) => void;
    onEntryDeleted: (entryId: string) => void;
    groups: ProductGroup[];
    onProductGroupUpdated: ( productId: string, groupId: string, groupName: string ) => void;  
    editingEntryId: string | null;
    setEditingEntryId: (entryId: string | null) => void;  
}

const formatNumber = (value: number) =>
    new Intl.NumberFormat("sv-SE", {
        maximumFractionDigits: 2,
    }).format(value);

// Makes a product-row clickable and makes the row fold out into a detailed view.
function FoldOutRow({
    product,
    materials,
    onMaterialUpdated,
    onMaterialAdded,
    onMaterialDeleted,
    entries,
    quantity,
    weightPerUnit,
    totalWeight,
    isOpen,
    onToggle,
    onOpen,
    onEntryUpdated,
    onEntryDeleted,
    groups,
    onProductGroupUpdated,
    editingEntryId,
    setEditingEntryId,

}: Props) {
    // Check if the product is missing its group or material information.
    const missingGroup = product.groupId === null;
    const missingMaterials = materials.length === 0;

    // Tracks product group editing.
    const [isEditingGroup, setIsEditingGroup] = useState(false);
    const [selectedGroupId, setSelectedGroupId] = useState("");
    const [savingGroup, setSavingGroup] = useState(false);
    const [groupError, setGroupError] = useState<string | null>(null);

    // Opens the product details and starts editing if there is only one entry.
    function handleEdit() {
        onOpen();

        if (entries.length === 1) {
            setEditingEntryId(entries[0].id);
        } else {
            setEditingEntryId(null);
        }
    }

    // Starts editing the product group.
    function handleEditGroup() {
        setSelectedGroupId(product.groupId ?? "");
        setGroupError(null);
        setIsEditingGroup(true);
    }

    // Cancels product group editing.
    function handleCancelGroup() {
        setIsEditingGroup(false);
        setGroupError(null);
    }

    // Saves the selected product group to the backend.
    async function handleSaveGroup() {
        if (savingGroup) return;

        const selectedGroup = groups.find(
            (group) => group.id === selectedGroupId
        );

        if (!selectedGroup) return;

        setSavingGroup(true);
        setGroupError(null);

        try {
            await updateProductGroup(product.id, {
                groupId: selectedGroup.id,
            });

            setIsEditingGroup(false);

            onProductGroupUpdated(
                product.id,
                selectedGroup.id,
                selectedGroup.name
            );
        } catch (error) {
            setGroupError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte spara produktgruppen."
            );
        } finally {
            setSavingGroup(false);
        }
    }

    return (
        <>
            <tr
                className={
                    isOpen
                        ? "energy-row energy-row-open"
                        : "energy-row"
                }
                onClick={() => {
                    if (isEditingGroup || savingGroup) {
                        return;
                    }

                if (isOpen && entries.some((entry) => entry.id === editingEntryId)) {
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

                <td onClick={(event) => event.stopPropagation()}>
                    {isEditingGroup ? (
                        <>
                            <select
                                aria-label="Produktgrupp"
                                className={
                                    selectedGroupId === ""
                                        ? "form-select form-select-sm energy-field energy-field-missing"
                                        : "form-select form-select-sm energy-field"
                                }
                                value={selectedGroupId}
                                disabled={savingGroup}
                                autoFocus
                                onChange={(event) =>
                                    setSelectedGroupId(event.target.value)
                                }
                            >
                                <option value="">Välj grupp</option>

                                {groups.map((group) => (
                                    <option key={group.id} value={group.id}>{group.name}</option>
                                ))}
                            </select>

                            {groupError && (
                                <div className="small text-danger mt-1">{groupError}</div>
                            )}
                        </>
                    ) : missingGroup ? (
                        <AddButton text="Lägg till grupp" onClick={handleEditGroup}/>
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

                <td className="text-end" onClick={(event) => event.stopPropagation()}>
                    {isEditingGroup ? (
                        <div className="d-inline-flex align-items-center gap-1">
                            <button type="button" aria-label="Avbryt" className="btn btn-sm energy-edit-button" 
                                disabled={savingGroup}
                                onClick={handleCancelGroup}>
                                <X size={18} />
                            </button>

                            <button type="button" className="btn btn-sm energy-save-button d-inline-flex align-items-center gap-1"
                                disabled={ savingGroup || selectedGroupId === "" || selectedGroupId === product.groupId }
                                onClick={handleSaveGroup}
                            >
                                <Check size={16} />
                                Spara
                            </button>
                        </div>
                    ) : (
                        <button type="button" aria-label="Redigera periodposter" className="btn btn-sm energy-edit-button"
                            disabled={entries.length === 0}
                            onClick={handleEdit}
                        >
                            <Pencil size={16} />
                        </button>
                    )}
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
                            onMaterialUpdated={(materialId, weightKg) => onMaterialUpdated(product.id, materialId, weightKg)}
                            onMaterialAdded={(material) => onMaterialAdded(product.id, material)}
                            onMaterialDeleted={(materialId) => onMaterialDeleted(product.id, materialId)}
                            entries={entries}
                            quantity={quantity}
                            weightPerUnit={weightPerUnit}
                            totalWeight={totalWeight}
                            onEntryUpdated={onEntryUpdated}
                            onEntryDeleted={onEntryDeleted}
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