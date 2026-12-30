import { useEffect, useState } from "react";
import type { ProductGroup, SoldProducts } from "../../types/soldProducts";
import { getProductGroups, getSoldProducts } from "../../Services/soldProductsService";

// The tab for product groups used in scope 3.11 and 3.12.
// null = not fetched yet
// The products are only used to count how many each group has
function ProductGroupsTab() {
    const [groups, setGroups] = useState<ProductGroup[] | null>(null);
    const [products, setProducts] = useState<SoldProducts[]>([]);
    const [loadError, setLoadError] = useState<string | null>(null);

    useEffect(() => {
        let active = true;

        Promise.all([getProductGroups(), getSoldProducts()])
            .then(([fetchedGroups, fetchedProducts]) => {
                if (!active) return;
                setGroups(fetchedGroups);
                setProducts(fetchedProducts);
                setLoadError(null);
            })
            .catch((error: Error) => {
                if (active) setLoadError(error.message);
            });

        return () => { active = false; };
    }, []);

    function countProducts(groupId: string): number {
        return products.filter((product) => product.groupId === groupId).length;
    }

    if (loadError !== null) {
        return <div className="alert alert-danger" role="alert">{loadError}</div>;
    }

    if (groups === null) {
        return <section className="energy-box">Hämtar data ..</section>;
    }

    return (
        <section className="energy-box">
            <h2 className="fs-5 mb-3">Produktgrupper</h2>

            {groups.length === 0 ? (
                <p className="text-secondary mb-0">Inga produktgrupper ännu.</p>
            ) : (
                <div className="table-responsive">
                    <table className="table align-middle mb-0">
                        <thead className="energy-table-header">
                            <tr>
                                <th>Produktgrupp</th>
                                <th className="text-end">Antal produkter</th>
                            </tr>
                        </thead>

                        <tbody>
                            {groups.map((group) => (
                                <tr key={group.id}>
                                    <td className="fw-semibold">{group.name}</td>
                                    <td className="text-end">{countProducts(group.id)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}

export default ProductGroupsTab;


