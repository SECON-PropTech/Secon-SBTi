import { useEffect, useState } from "react";
import { Plus } from "lucide-react";
import type { ProductGroup, SoldProducts } from "../../types/soldProducts";
import { getProductGroups, getSoldProducts } from "../../Services/soldProductsService";
import { useToast } from "../../hooks/useToast";
import Toast from "../Users/Toast";
import ProductGroupDialog from "./ProductGroupDialog";

// The tab for product groups used in scope 3.11 and 3.12
// null = not fetched yet
// The products are only used to count how many each group has
// Counts up when something is saved, and then the list is fetched again
function ProductGroupsTab() {
    const [groups, setGroups] = useState<ProductGroup[] | null>(null);
    const [products, setProducts] = useState<SoldProducts[]>([]);
    const [loadError, setLoadError] = useState<string | null>(null);
    const [reloadCount, setReloadCount] = useState(0);
    const [isAdding, setIsAdding] = useState(false);
    const [toast, setToast] = useToast();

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
    }, [reloadCount]);

    function countProducts(groupId: string): number {
        return products.filter((product) => product.groupId === groupId).length;
    }

    function handleAdded(name: string) {
        setIsAdding(false);
        setToast(name + " tillagd");
        setReloadCount(reloadCount + 1);
    }

    if (loadError !== null) {
        return <div className="alert alert-danger" role="alert">{loadError}</div>;
    }

    if (groups === null) {
        return <section className="energy-box">Hämtar data ..</section>;
    }

    return (
        <>
            <div className="products-actions">
                <button type="button" className="users-primary-button" onClick={() => setIsAdding(true)}>
                    <Plus size={16}/>
                    Lägg till produktgrupp
                </button>
            </div>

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

            {isAdding && (
                <ProductGroupDialog
                    existingNames={groups.map((group) => group.name)}
                    onClose={() => setIsAdding(false)}
                    onSaved={handleAdded}/>
            )}

            {toast !== null && <Toast title={toast} onClose={() => setToast(null)}/>}
        </>
    );
}

export default ProductGroupsTab;


