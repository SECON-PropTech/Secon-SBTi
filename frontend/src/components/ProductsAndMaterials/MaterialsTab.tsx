import { useEffect, useState } from "react";
import { Pencil, Plus } from "lucide-react";
import type { Material, Treatment } from "../../types/material";
import type { ProductMaterials } from "../../types/soldProducts";
import { getMaterials, getTreatments } from "../../Services/materialService";
import { getAllProductMaterials } from "../../Services/soldProductsService";
import { useToast } from "../../hooks/useToast";
import Toast from "../Users/Toast";
import MaterialDialog from "./MaterialDialog";

// The tab for materials and their end-of-life treatments used in scope 3.12
function MaterialsTab() {
    // null = not fetched yet
    const [materials, setMaterials] = useState<Material[] | null>(null);
    const [treatments, setTreatments] = useState<Treatment[]>([]);
    // The products are only used to count how many contain each material
    const [products, setProducts] = useState<ProductMaterials[]>([]);
    const [loadError, setLoadError] = useState<string | null>(null);
    // Counts up when something is saved, and then the list is fetched again
    const [reloadCount, setReloadCount] = useState(0);

    const [isAdding, setIsAdding] = useState(false);
    // The material being edited, null = none
    const [editedMaterial, setEditedMaterial] = useState<Material | null>(null);
    const [toast, setToast] = useToast();

    useEffect(() => {
        let active = true;

        Promise.all([getMaterials(), getTreatments(), getAllProductMaterials()])
            .then(([fetchedMaterials, fetchedTreatments, fetchedProducts]) => {
                if (!active) return;
                setMaterials(fetchedMaterials);
                setTreatments(fetchedTreatments);
                setProducts(fetchedProducts);
                setLoadError(null);
            })
            .catch((error: Error) => {
                if (active) setLoadError(error.message);
            });

        return () => { active = false; };
    }, [reloadCount]);

    function countProducts(materialId: string): number {
        return products.filter((product) =>
            product.materials.some((material) => material.materialId === materialId)).length;
    }

    function closeDialog() {
        setIsAdding(false);
        setEditedMaterial(null);
    }

    function handleSaved(message: string) {
        closeDialog();
        setToast(message);
        setReloadCount(reloadCount + 1);
    }

    if (loadError !== null) {
        return <div className="alert alert-danger" role="alert">{loadError}</div>;
    }

    if (materials === null) {
        return <section className="energy-box">Hämtar data ..</section>;
    }

    return (
        <>
            <div className="products-actions">
                <button type="button" className="users-primary-button" onClick={() => setIsAdding(true)}>
                    <Plus size={16}/>
                    Lägg till material
                </button>
            </div>

            <section className="energy-box">
                <h2 className="fs-5 mb-3">Material och behandlingar</h2>

                {materials.length === 0 ? (
                    <p className="text-secondary mb-0">Inga material ännu.</p>
                ) : (
                    <div className="table-responsive">
                        <table className="table align-middle mb-0">
                            <thead className="energy-table-header">
                                <tr>
                                    <th>Material</th>
                                    <th>Behandling</th>
                                    <th className="text-end">Antal produkter</th>
                                    <th className="text-end">Åtgärder</th>
                                </tr>
                            </thead>

                            <tbody>
                                {materials.map((material) => (
                                    <tr key={material.id}>
                                        <td className="fw-semibold">{material.name}</td>
                                        <td>{material.treatmentName}</td>
                                        <td className="text-end">{countProducts(material.id)}</td>
                                        <td className="text-end">
                                            <button
                                                type="button"
                                                className="btn btn-sm energy-edit-button"
                                                aria-label={"Redigera " + material.name}
                                                onClick={() => setEditedMaterial(material)}>
                                                <Pencil size={16}/>
                                            </button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>

            {(isAdding || editedMaterial !== null) && (
                <MaterialDialog
                    material={editedMaterial}
                    productCount={editedMaterial === null ? 0 : countProducts(editedMaterial.id)}
                    materials={materials}
                    treatments={treatments}
                    onClose={closeDialog}
                    onTreatmentCreated={(treatment) => setTreatments([...treatments, treatment])}
                    onSaved={handleSaved}/>
            )}

            {toast !== null && <Toast title={toast} onClose={() => setToast(null)}/>}
        </>
    );
}

export default MaterialsTab;
