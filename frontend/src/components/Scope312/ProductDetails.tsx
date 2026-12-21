import { useState } from "react";
import { Calculator, Recycle, TriangleAlert, Pencil, CircleCheckBig, EqualApproximately } from "lucide-react";
import EditPeriodEntry from "./EditPeriodEntry";
import { updateProductPeriodEntry, updateProductMaterialWeight, getMaterials } from "../../Services/soldProductsService";
import { formatDate } from "../../utils/format";
import type { SoldProducts, ProductMaterial, ProductPeriodEntry, UpdateProductPeriodEntry, Material} from "../../types/soldProducts";
import EditProductMaterial from "./EditProductMaterial";
import AddProductMaterial from "./AddProductMaterial";
import AddButton from "../Scope311/AddButton";

// Data sent from FoldOutRow
type Props = {
    product: SoldProducts;
    materials: ProductMaterial[];
    entries: ProductPeriodEntry[];
    quantity: number;
    weightPerUnit: number;
    totalWeight: number;
    onEntryUpdated: ( entryId: string, data: UpdateProductPeriodEntry ) => void;
    editingEntryId: string | null;
    setEditingEntryId: (entryId: string | null) => void;
    onMaterialUpdated: ( materialId: string, weightKg: number ) => void;
    onMaterialAdded: (material: ProductMaterial) => void;
};

const formatNumber = (value: number) =>
    new Intl.NumberFormat("sv-SE", {
        maximumFractionDigits: 2,
    }).format(value);

// ProductDetails presents all the details for a specific product for the selected time period
function ProductDetails({
    product,
    materials,
    onMaterialAdded,
    onMaterialUpdated,
    entries,
    quantity,
    weightPerUnit,
    totalWeight,
    onEntryUpdated,
    editingEntryId,
    setEditingEntryId,
}: Props) {

    const [editingMaterialId, setEditingMaterialId] =
    useState<string | null>(null);

    // Tracks material creation and available materials.
    const [isAddingMaterial, setIsAddingMaterial] = useState(false);
    const [availableMaterials, setAvailableMaterials] = useState<Material[]>([]);
    const [loadingMaterials, setLoadingMaterials] = useState(false);
    const [materialsError, setMaterialsError] = useState<string | null>(null);
    
    // Check if the product is missing material information.
    const missingMaterials = materials.length === 0;

    // Fetches available materials when the user starts adding a material.
    async function handleAddMaterial() {
        if (loadingMaterials) return;

        setLoadingMaterials(true);
        setMaterialsError(null);

        try {
            const result = await getMaterials();

            setAvailableMaterials(result);
            setEditingMaterialId(null);
            setIsAddingMaterial(true);
        } catch (error) {
            setMaterialsError(
                error instanceof Error
                    ? error.message
                    : "Kunde inte hämta tillgängliga material."
            );
        } finally {
            setLoadingMaterials(false);
        }
    }

    // Excludes materials already registered for the product.
    const selectableMaterials = availableMaterials.filter(
        (availableMaterial) =>
            !materials.some(
                (material) => material.materialId === availableMaterial.id
            )
    );
    
    return (
        <div>
            {/* Basic information about the product */}
            <dl className="energy-details-grid">
                <div>
                    <dt>Antal registrerade produkter</dt>
                    <dd>{formatNumber(quantity)} st</dd>
                </div>

                <div>
                    <dt>Materialvikt per produkt</dt>
                    <dd>
                        {missingMaterials ? (
                            <span className="energy-missing-text">
                                <TriangleAlert size={16} className="energy-warning-icon" />
                                {" "}Saknar materialuppgifter
                            </span>
                        ) : (
                            <>{formatNumber(weightPerUnit)} kg</>
                        )}
                    </dd>
                </div>

                <div>
                    <dt>Total materialvikt</dt>
                    <dd>
                        {missingMaterials ? (
                            <span className="energy-missing-text">
                                Ej beräknad
                            </span>
                        ) : (
                            <>{formatNumber(totalWeight)} kg</>
                        )}
                    </dd>
                </div>

                <div>
                    <dt>Mätkvalitet</dt>
                    <dd>
                        {/* Show different colors depending on if the data is measured or estimated */}
                        {product.measurementQuality === "measured" ? (
                            <span className="energy-pill energy-pill-green">Uppmätt</span>
                        ) : (
                            <span className="energy-pill">Uppskattad</span>
                        )}
                    </dd>
                </div>

                <div>
                    <dt>Förväntad livslängd</dt>
                    <dd>
                        {product.lifetimeYears !== null
                            ? `${formatNumber(product.lifetimeYears)} år`
                            : "Ej angiven"}
                    </dd>
                </div>

                <div>
                    <div>
                        <dt>Kommentar</dt>
                        <dd>
                            {product.comment?.trim() || (
                                <span className="energy-no-comment">Ingen kommentar</span>
                            )}
                        </dd>
                    </div>
                </div>
            </dl>
            {/* A list of the materiala and their end-of-life treatment*/}
            <h4 className="fs-6 fw-bold mt-4 mb-3 d-flex align-items-center gap-2">
                <Recycle size={18} />Material och slutbehandling</h4>

            {materials.length === 0 && !isAddingMaterial ? (
                <p className="energy-missing-text">Produkten saknar registrerade material.</p>
            ) : (
                <div className="table-responsive">
                    <table className="table table-sm align-middle">
                        <thead>
                            <tr>
                                <th>Material</th>
                                <th className="text-end">Vikt (kg)</th>
                                <th>Slutbehandling</th>
                                <th></th>
                            </tr>
                        </thead>

                        <tbody>
                            {materials.map((material) =>
                                editingMaterialId === material.materialId ? (
                                    <EditProductMaterial
                                        key={material.materialId}
                                        material={material}
                                        onSave={async (data) => {
                                            // Save the updated material weight.
                                            await updateProductMaterialWeight(
                                                product.id,
                                                material.materialId,
                                                data
                                            );

                                            // Update the material in the table.
                                            onMaterialUpdated(
                                                material.materialId,
                                                data.weightKg
                                            );

                                            // Close the edit row after saving.
                                            setEditingMaterialId(null);
                                        }}
                                        onCancel={() => setEditingMaterialId(null)}
                                    />
                                ) : (
                                    <tr key={material.materialId}>
                                        <td>{material.materialName}</td>

                                        <td className="text-end">{formatNumber(material.weightKg)}</td>

                                        <td>{material.treatmentName}</td>

                                        <td className="text-end">
                                            <button
                                                type="button"
                                                aria-label="Redigera materialvikt"
                                                className="btn btn-sm energy-edit-button"
                                                disabled={isAddingMaterial || loadingMaterials}
                                                onClick={() =>
                                                    setEditingMaterialId(material.materialId)
                                                }
                                            >
                                                <Pencil size={16} />
                                            </button>
                                        </td>
                                    </tr>
                                )
                            )}
                            {isAddingMaterial && (
                                <AddProductMaterial
                                    materials={selectableMaterials}
                                    onSave={async (material, weightKg) => {
                                        // Save the new material in the backend.
                                        await updateProductMaterialWeight( product.id, material.id, { weightKg });

                                        // Add the material to the frontend.
                                        onMaterialAdded({
                                            materialId: material.id,
                                            materialName: material.name,
                                            weightKg,
                                            treatmentId: material.treatmentId,
                                            treatmentName: material.treatmentName,
                                        });

                                        setIsAddingMaterial(false);
                                    }}
                                    onCancel={() => setIsAddingMaterial(false)}
                                />
                            )}
                        </tbody>
                    </table>
                </div>
            )}

            {!isAddingMaterial && editingMaterialId === null && (
                <AddButton
                    text={loadingMaterials ? "Hämtar material..." : "Lägg till material"} onClick={handleAddMaterial}
                />
            )}

            {materialsError && (
                <div className="small text-danger mt-1" role="alert">
                    {materialsError}
                </div>
            )}

            {isAddingMaterial && selectableMaterials.length === 0 && (
                <p className="small text-secondary">Det finns inga fler material att lägga till.</p>
            )}

            {entries.length === 0 ? (
                <p className="text-secondary">Inga registreringar för vald period.</p>
            ) : (
                <div className="table-responsive">
                    <table className="energy-sales-table">
                        <thead>
                            <tr>
                                <th>Datum</th>
                                <th className="text-end">Antal</th>
                                <th>Mätkvalitet</th>
                                <th>Kommentar</th>
                                <th></th> 
                            </tr>
                        </thead>

                        <tbody>
                            {entries.map((entry) =>
                                editingEntryId === entry.id ? (
                                    <EditPeriodEntry
                                        key={entry.id}
                                        entry={entry}
                                        onSave={async (data: UpdateProductPeriodEntry) => {
                                            // Save the updated period entry to the backend.
                                            await updateProductPeriodEntry(product.id, entry.id, data);

                                            // Update the period entry in the table.
                                            onEntryUpdated(entry.id, data);

                                            // Close the edit row after a successful update.
                                            setEditingEntryId(null);
                                        }}
                                        onCancel={() => setEditingEntryId(null)}
                                    />
                                ) : (
                                    <tr key={entry.id}>
                                        <td>{formatDate(entry.date)}</td>
                                        <td className="text-end">{formatNumber(entry.quantity)}</td>
                                        <td>
                                            <span className="energy-sales-quality">
                                                {entry.measurementQuality === "measured"
                                                    ? <CircleCheckBig size={14} />
                                                    : <EqualApproximately size={14} />}
                                                {entry.measurementQuality === "measured"
                                                    ? "Uppmätt"
                                                    : "Uppskattad"}
                                            </span>
                                        </td>
                                        <td>
                                            {entry.comment?.trim() || <span className="energy-no-comment">Ingen kommentar</span>}
                                        </td>
                                        <td className="text-end">
                                            <button
                                                type="button"
                                                aria-label="Redigera periodpost"
                                                className="btn btn-sm energy-edit-button"
                                                onClick={() => setEditingEntryId(entry.id)}
                                            >
                                                <Pencil size={16} />
                                            </button>
                                        </td>
                                    </tr>
                                )
                            )}
                        </tbody>
                    </table>
                </div>
            )}
            {/* Show the calculation only when material information exists. */}
            <div className="energy-calculation mt-3">
                {missingMaterials ? (
                    <>
                        <TriangleAlert size={16} className="energy-warning-icon" />
                        <span>Kan inte beräkna materialvikt – materialuppgifter saknas.</span>
                    </>
                ) : (
                    <>
                        <Calculator size={16} />
                        <span>{formatNumber(quantity)} st</span>
                        <span> × </span>
                        <span>{formatNumber(weightPerUnit)} kg/st</span>
                        <span> = </span>
                        <strong>{formatNumber(totalWeight)} kg</strong>
                    </>
                )}
            </div>
        </div>
    );
}

export default ProductDetails;