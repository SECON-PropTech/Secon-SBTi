import { useEffect, useState } from "react";
import type { Material } from "../../types/material";
import type { ProductMaterials } from "../../types/soldProducts";
import { getMaterials } from "../../Services/materialService";
import { getAllProductMaterials } from "../../Services/soldProductsService";

// The tab for materials and their end-of-life treatments used in scope 3.12
function MaterialsTab() {
    // null = not fetched yet
    const [materials, setMaterials] = useState<Material[] | null>(null);
    // The products are only used to count how many contain each material
    const [products, setProducts] = useState<ProductMaterials[]>([]);
    const [loadError, setLoadError] = useState<string | null>(null);

    useEffect(() => {
        let active = true;

        Promise.all([getMaterials(), getAllProductMaterials()])
            .then(([fetchedMaterials, fetchedProducts]) => {
                if (!active) return;
                setMaterials(fetchedMaterials);
                setProducts(fetchedProducts);
                setLoadError(null);
            })
            .catch((error: Error) => {
                if (active) setLoadError(error.message);
            });

        return () => { active = false; };
    }, []);

    function countProducts(materialId: string): number {
        return products.filter((product) =>
            product.materials.some((material) => material.materialId === materialId)).length;
    }

    if (loadError !== null) {
        return <div className="alert alert-danger" role="alert">{loadError}</div>;
    }

    if (materials === null) {
        return <section className="energy-box">Hämtar data ..</section>;
    }

    return (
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
                            </tr>
                        </thead>

                        <tbody>
                            {materials.map((material) => (
                                <tr key={material.id}>
                                    <td className="fw-semibold">{material.name}</td>
                                    <td>{material.treatmentName}</td>
                                    <td className="text-end">{countProducts(material.id)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}

export default MaterialsTab;
