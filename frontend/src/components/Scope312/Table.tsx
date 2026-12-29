import { useEffect, useMemo, useState } from "react";
import { CircleCheck, TriangleAlert, Info } from "lucide-react";

import Tooltip from "../Scope311/Tooltip";
import type {
    SoldProducts,
    ProductMaterials,
    ProductMaterial,
    ProductPeriodEntry,
    ProductFilter,
    UpdateProductPeriodEntry,
    ProductGroup,
} from "../../types/soldProducts";
import {
    getProductPeriod,
    getProductGroups,
} from "../../Services/soldProductsService";
import FoldOutRow from "./FoldOutRow";

// Data and filter sent from Scope312HomePage.
type Props = {
    products: SoldProducts[];
    productMaterials: ProductMaterials[];
    onMaterialUpdated: ( productId: string, materialId: string, weightKg: number ) => void;
    onMaterialAdded: ( productId: string, material: ProductMaterial ) => void;
    onMaterialDeleted: (productId: string, materialId: string) => void;
    year: number;
    selectedMonth: string;
    onProductGroupUpdated: ( productId: string, groupId: string, groupName: string ) => void;
};

const formatNumber = (value: number) =>
    new Intl.NumberFormat("sv-SE", { maximumFractionDigits: 2 }).format(value);

// Table shows sold products for the chosen time-period.
function Table({
    products,
    productMaterials,
    onMaterialUpdated,
    onMaterialAdded,
    onMaterialDeleted,
    year,
    selectedMonth,
    onProductGroupUpdated,
}: Props) {
    // Folded out product-rows.
    const [openIds, setOpenIds] = useState<string[]>([]);

    // Tracks which period entry is currently being edited.
    const [editingEntryId, setEditingEntryId] = useState<string | null>(null);

    // Tracks the selected product filter.
    const [productFilter, setProductFilter] = useState<ProductFilter>("all");
    const productIds = useMemo(
        () => products.map((product) => product.id),
        [products]
    );
    const [entries, setEntries] = useState<ProductPeriodEntry[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    // Available product groups.
    const [groups, setGroups] = useState<ProductGroup[]>([]);
    const [groupsError, setGroupsError] = useState<string | null>(null);

    // Fetches available product groups from the backend.
    useEffect(() => {
        let active = true;

        async function loadGroups() {
            try {
                const result = await getProductGroups();

                if (active) setGroups(result);
            } catch {
                if (active) {
                    setGroupsError("Kunde inte hämta produktgrupper.");
                }
            }
        }

        loadGroups();

        return () => {
            active = false;
        };
    }, []);

    // Fetches period entries from the backend when products or year change.
    useEffect(() => {
        let active = true;

        async function loadEntries() {
            setLoading(true);
            setError(null);
            setEntries([]);

            try {
                const results = await Promise.all(
                    productIds.map((id) => getProductPeriod(id, year))
                );

                // Prevents outdated API requests from updating the component.
                if (active) setEntries(results.flat());
            } catch (error: unknown) {
                if (active) {
                    setError(
                        error instanceof Error
                            ? error.message
                            : "Kunde inte hämta periodposter."
                    );
                }
            } finally {
                if (active) setLoading(false);
            }
        }

        loadEntries();

        return () => {
            active = false;
        };
    }, [productIds, year]);

    // Filters period entries after chosen time-period.
    const filteredEntries = useMemo(() => {
        if (selectedMonth === "all") {
            return entries;
        }

        return entries.filter(
            (entry) => entry.date.split("-")[1] === selectedMonth
        );
    }, [entries, selectedMonth]);

    // Combines each product with its materials and period entries.
    const rows = useMemo(
        () =>
            products
                .map((product) => {
                    const materialData = productMaterials.find(
                        (item) => item.productId === product.id
                    );

                    const productEntries = filteredEntries.filter(
                        (entry) => entry.productId === product.id
                    );

                    // Sums up all sold products within the chosen time-period.
                    const quantity = productEntries.reduce(
                        (sum, entry) => sum + entry.quantity,
                        0
                    );

                    // Sums up material-weight for a product.
                    const materials = materialData?.materials ?? [];
                    const weightPerUnit = materials.reduce(
                        (sum, material) => sum + material.weightKg,
                        0
                    );

                    return {
                        product,
                        materials,
                        entries: productEntries,
                        quantity,
                        weightPerUnit,
                        totalWeight: quantity * weightPerUnit,
                        incomplete:
                            product.groupId === null || materials.length === 0,
                    };
                })
                // Products that have not been sold will not show.
                .filter((row) => row.quantity > 0),
        [products, productMaterials, filteredEntries]
    );

    // Counts products with missing material or product group.
    const incompleteCount = rows.filter((row) => row.incomplete).length;
    const countedCount = rows.filter((row) => row.materials.length > 0).length;

    // Filters which products will be shown in the table.
    const visibleRows =
        productFilter === "incomplete"
            ? rows.filter((row) => row.incomplete)
            : rows;

    // allOpen will be true when all the FoldOutRows are open.
    const allOpen =
        visibleRows.length > 0 &&
        visibleRows.every((row) => openIds.includes(row.product.id));

    // Total known material weight for the visible products.
    const totalWeight = visibleRows.reduce(
        (sum, row) => sum + row.totalWeight,
        0
    );

    // Updates the period entry in the table after a successful save.
    function handleEntryUpdated(
        entryId: string,
        data: UpdateProductPeriodEntry
    ) {
        setEntries((previous) =>
            previous
                .map((entry) =>
                    entry.id === entryId ? { ...entry, ...data } : entry
                )
                .filter((entry) => Number(entry.date.slice(0, 4)) === year)
        );
    }

    // Removes the period entry after a successful deletion.
    function handleEntryDeleted(entryId: string) {
        setEntries((previous) =>
            previous.filter((entry) => entry.id !== entryId)
        );

        setEditingEntryId((previous) =>
            previous === entryId ? null : previous
        );
    }

    // Changes the product filter and closes active editing.
    function handleFilterChange(filter: ProductFilter) {
        setProductFilter(filter);
        setEditingEntryId(null);
    }

    // Folds out or in a specific row.
    function toggleRow(productId: string) {
        setOpenIds((previous) =>
            previous.includes(productId)
                ? previous.filter((id) => id !== productId)
                : [...previous, productId]
        );
    }

    // Folds out or in all the rows.
    function toggleAll() {
        if (allOpen) {
            setOpenIds([]);
            setEditingEntryId(null);
        } else {
            setOpenIds(visibleRows.map((row) => row.product.id));
        }
    }

    // Opens a specific product row if it is not already open.
    function openRow(productId: string) {
        setOpenIds((previous) =>
            previous.includes(productId)
                ? previous
                : [...previous, productId]
        );
    }

    if (loading) {
        return <p className="text-secondary">Hämtar periodposter...</p>;
    }

    if (error) {
        return <div className="alert alert-danger">{error}</div>;
    }

    if (rows.length === 0) {
        return (
            <p className="text-secondary mb-0">
                Inga produkter registrerade för den valda perioden.
            </p>
        );
    }

    return (
        <div>
            {groupsError && (
                <div className="alert alert-warning">{groupsError}</div>
            )}

            <div className="d-flex justify-content-between align-items-start gap-3 mb-3">
                <div>
                    <h3 className="fs-4 fw-bold mb-2">Sålda produkter</h3>

                    {/* Filters for products with missing information. */}
                    <div className="d-flex flex-wrap align-items-center gap-2">
                        <button
                            type="button"
                            className={
                                productFilter === "all"
                                    ? "energy-chip energy-chip-active"
                                    : "energy-chip"
                            }
                            onClick={() => handleFilterChange("all")}
                        >
                            Alla
                            <span className="energy-chip-count">
                                {rows.length}
                            </span>
                        </button>

                        <button
                            type="button"
                            className={
                                productFilter === "incomplete"
                                    ? "energy-chip energy-chip-warning"
                                    : "energy-chip"
                            }
                            onClick={() => handleFilterChange("incomplete")}
                        >
                            <TriangleAlert
                                size={16}
                                className="energy-warning-icon"
                            />
                            Behöver kompletteras
                            <span className="energy-chip-count">
                                {incompleteCount}
                            </span>
                        </button>

                        <span className="d-flex align-items-center gap-1 text-secondary">
                            <CircleCheck size={16} className="text-success" />
                            {countedCount} av {rows.length} med material och
                            registrerat antal
                        </span>
                    </div>
                </div>

                <button
                    type="button"
                    className="btn energy-outline-button"
                    onClick={toggleAll}
                >
                    {allOpen ? "Fäll ihop alla" : "Fäll ut alla"}
                </button>
            </div>

            {visibleRows.length === 0 ? (
                <p className="text-secondary">
                    Inga produkter matchar det valda filtret.
                </p>
            ) : (
                <div className="table-responsive">
                    <table className="table align-middle mb-0">
                        <thead className="energy-table-header">
                            <tr>
                                <th className="energy-chevron-cell"></th>
                                <th>Produkt</th>
                                <th>Produktgrupp</th>
                                <th className="text-end">Antal</th>
                                <th className="text-end">Vikt/st (kg)</th>
                                <th className="text-end">
                                    Total vikt (kg){" "}
                                    <Tooltip text="Antal registrerade produkter × materialvikt per produkt">
                                        <Info size={14} />
                                    </Tooltip>
                                </th>
                                <th className="text-end">Åtgärder</th>
                            </tr>
                        </thead>

                        <tbody>
                            {visibleRows.map((row) => (
                                <FoldOutRow
                                    key={row.product.id}
                                    product={row.product}
                                    materials={row.materials}
                                    onMaterialUpdated={onMaterialUpdated}
                                    onMaterialAdded={onMaterialAdded}
                                    onMaterialDeleted={onMaterialDeleted}
                                    entries={row.entries}
                                    quantity={row.quantity}
                                    weightPerUnit={row.weightPerUnit}
                                    totalWeight={row.totalWeight}
                                    isOpen={openIds.includes(row.product.id)}
                                    onToggle={() => toggleRow(row.product.id)}
                                    onOpen={() => openRow(row.product.id)}
                                    onEntryUpdated={handleEntryUpdated}
                                    onEntryDeleted={handleEntryDeleted}
                                    groups={groups}
                                    onProductGroupUpdated={onProductGroupUpdated}
                                    editingEntryId={editingEntryId}
                                    setEditingEntryId={setEditingEntryId}
                                />
                            ))}
                        </tbody>

                        <tfoot>
                            <tr className="fw-bold">
                                <td></td>
                                <td colSpan={4}>Total känd materialvikt</td>
                                <td className="text-end">
                                    {visibleRows.every(
                                        (row) => row.materials.length === 0
                                    )
                                        ? "Ej beräknad"
                                        : formatNumber(totalWeight)}
                                </td>
                                <td></td>
                            </tr>
                        </tfoot>
                    </table>
                </div>
            )}
        </div>
    );
}

export default Table;