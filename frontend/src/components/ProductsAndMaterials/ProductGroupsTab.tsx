import { useEffect, useState } from "react";
import { Plus, Trash2 } from "lucide-react";
import type { ProductGroup, SoldProducts } from "../../types/soldProducts";
import { getProductGroups, getSoldProducts } from "../../Services/soldProductsService";
import { deleteProductGroup } from "../../Services/productGroupService";
import { useToast } from "../../hooks/useToast";
import ConfirmDialog from "../Users/ConfirmDialog";
import Toast from "../Users/Toast";
import ProductGroupDialog from "./ProductGroupDialog";

// The tab for product groups used in scope 3.11 and 3.12
// null = not fetched yet
// The products are only used to count how many each group has
// Counts up when something is saved and then the list is fetched again
// The group in the confirmation, null = no confirmation is open
function ProductGroupsTab() {
    const [groups, setGroups] = useState<ProductGroup[] | null>(null);
    const [products, setProducts] = useState<SoldProducts[]>([]);
    const [loadError, setLoadError] = useState<string | null>(null);
    const [reloadCount, setReloadCount] = useState(0);
    const [isAdding, setIsAdding] = useState(false);
    const [groupToDelete, setGroupToDelete] = useState<ProductGroup | null>(null);
    const [isDeleting, setIsDeleting] = useState(false);
    const [deleteError, setDeleteError] = useToast(5000);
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
        setDeleteError(null);
        setToast(name + " tillagd");
        setReloadCount(reloadCount + 1);
    }

    // A group that is used is never deleted
    function handleDeleteClick(group: ProductGroup) {
        const count = countProducts(group.id);

        if (count > 0) {
            setDeleteError(group.name + " används av " + count + (count === 1 ? " produkt" : " produkter") + " och kan inte tas bort.");
            return;
        }

        setDeleteError(null);
        setGroupToDelete(group);
    }

    async function handleDelete() {
        if (groupToDelete === null) return;

        setIsDeleting(true);

        try {
            await deleteProductGroup(groupToDelete.id);
            setToast(groupToDelete.name + " borttagen");
        } catch (error) {
            setDeleteError((error as Error).message);
        }

        // Fetched again after an error since the list was out of date
        setIsDeleting(false);
        setGroupToDelete(null);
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

                {deleteError !== null && <div className="alert alert-danger" role="alert">{deleteError}</div>}

                {groups.length === 0 ? (
                    <p className="text-secondary mb-0">Inga produktgrupper ännu.</p>
                ) : (
                    <div className="table-responsive">
                        <table className="table align-middle mb-0">
                            <thead className="energy-table-header">
                                <tr>
                                    <th>Produktgrupp</th>
                                    <th className="text-end">Antal produkter</th>
                                    <th className="text-end">Åtgärder</th>
                                </tr>
                            </thead>

                            <tbody>
                                {groups.map((group) => (
                                    <tr key={group.id}>
                                        <td className="fw-semibold">{group.name}</td>
                                        <td className="text-end">{countProducts(group.id)}</td>
                                        <td className="text-end">
                                            <button
                                                type="button"
                                                className="btn btn-sm energy-edit-button"
                                                aria-label={"Ta bort " + group.name}
                                                onClick={() => handleDeleteClick(group)}>
                                                <Trash2 size={16}/>
                                            </button>
                                        </td>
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

            {groupToDelete !== null && (
                <ConfirmDialog
                    title={"Ta bort " + groupToDelete.name + "?"}
                    body="Gruppen går inte längre att välja för produkter."
                    confirmText={isDeleting ? "Tar bort ..." : "Ta bort"}
                    isWorking={isDeleting}
                    onCancel={() => setGroupToDelete(null)}
                    onConfirm={handleDelete}/>
            )}

            {toast !== null && <Toast title={toast} onClose={() => setToast(null)}/>}
        </>
    );
}

export default ProductGroupsTab;


