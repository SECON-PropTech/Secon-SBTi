import { Fragment, useState, type ReactNode } from "react";
import { ChevronDown, ChevronRight, Pencil } from "lucide-react";
import type { SupplierOption } from "../../Services/suppliersService";
import type { DemoPurchase, PurchaseType } from "../../types/purchases";
import { formatDate, formatNumber } from "../../utils/format";
import PurchaseDetails from "./PurchaseDetails";

/** Data and actions provided by Scope31Overview. */
type PurchaseTableProps = {
    purchases: DemoPurchase[];
    suppliers: SupplierOption[] | null;
    activeTab: PurchaseType;
    isSaving: boolean;
    onEdit: (id: string) => void;
    editingPurchaseId: string | null;
    editForm: ReactNode;
    allocationEditingId: string | null;
    allocationForm: ReactNode;
    canEditAllocation: boolean;
    onEditAllocation: (purchaseId: string) => void;
};

/** Displays purchases with expandable details for goods. */
export default function PurchaseTable({
    purchases,
    suppliers,
    activeTab,
    isSaving,
    onEdit,
    editingPurchaseId,
    editForm,
    allocationEditingId,
    allocationForm,
    canEditAllocation,
    onEditAllocation,
}: PurchaseTableProps) {
    const [expandedPurchaseId, setExpandedPurchaseId] = useState<string | null>(
        null
    );
    const isGoodsTab = activeTab === "goods";

    // Multiple purchase rows can use the same supplier.
    const supplierNames = new Map(
        (suppliers ?? []).map((supplier) => [supplier.id, supplier.name])
    );

    function toggleDetails(purchaseId: string) {
        setExpandedPurchaseId((currentId) => {
            if (currentId === purchaseId) return null;
            return purchaseId;
        });
    }

    return (
        <div className="scope31__table-panel">
            <h2 className="fs-4 fw-bold mb-3">
                {isGoodsTab ? "Köpta varor" : "Köpta tjänster"}
            </h2>

            <div
                className="table-responsive scope31__table-scroll"
                role="region"
                aria-label="Registrerade inköp"
                tabIndex={0}
            >
                <table className="table align-middle mb-0">
                    <thead className="scope31__table-header">
                        <tr>
                            {isGoodsTab && (
                                <th scope="col">
                                    <span className="visually-hidden">Detaljer</span>
                                </th>
                            )}
                            <th scope="col">Datum</th>
                            <th scope="col">{isGoodsTab ? "Vara" : "Tjänst"}</th>
                            <th scope="col">Leverantör</th>
                            <th scope="col">Konto</th>
                            <th scope="col" className="text-end">
                                {isGoodsTab ? "Belopp / antal" : "Belopp (SEK)"}
                            </th>
                            {!isGoodsTab && <th scope="col">Datakvalitet</th>}
                            <th scope="col" className="text-end">
                                Åtgärder
                            </th>
                        </tr>
                    </thead>

                    <tbody>
                        {purchases.map((purchase) => {
                            const { data } = purchase;
                            const isQuantityPurchase = isGoodsTab && purchase.unit === "st";
                            const isExpanded =
                                isGoodsTab && expandedPurchaseId === purchase.id;
                            const isEditing = editingPurchaseId === purchase.id;
                            const isEditingAllocation = allocationEditingId === purchase.id;
                            const isRowEditing = editingPurchaseId !== null || allocationEditingId !== null;
                            const purchaseName =
                                data.name || (isGoodsTab ? "vara" : "tjänst");
                            const detailsAction = isExpanded
                                ? "Dölj detaljer"
                                : "Visa detaljer";

                            const supplierName =
                                data.supplierId && suppliers !== null
                                    ? supplierNames.get(data.supplierId) ??
                                      "Okänd leverantör"
                                    : "–";

                            return (
                                <Fragment key={purchase.id}>
                                    <tr>
                                        {isGoodsTab && (
                                            <td>
                                                <button
                                                    type="button"
                                                    className="btn btn-sm border-0 scope31__edit-button"
                                                    onClick={() => toggleDetails(purchase.id)}
                                                    disabled={isRowEditing}
                                                    aria-expanded={isExpanded}
                                                    aria-label={`${detailsAction} för ${purchaseName}`}
                                                    title={detailsAction}
                                                >
                                                    {isExpanded ? (
                                                        <ChevronDown size={18} aria-hidden="true" />
                                                    ) : (
                                                        <ChevronRight size={18} aria-hidden="true" />
                                                    )}
                                                </button>
                                            </td>
                                        )}

                                        <td className="text-nowrap">
                                            {formatDate(data.transactionDate)}
                                        </td>
                                        <td>{data.name || "–"}</td>
                                        <td className="scope31__supplier-cell">
                                            {supplierName}
                                        </td>
                                        <td>{data.accountNo || "–"}</td>
                                        <td className="text-end text-nowrap scope31__amount">
                                            {formatNumber(Number(data.amount))}
                                            {isGoodsTab && (isQuantityPurchase ? " st" : " SEK")}
                                        </td>

                                        {!isGoodsTab && (
                                            <td>
                                                <span className="scope31__quality">
                                                    {data.measurementQuality === "measured"
                                                        ? "Uppmätt"
                                                        : "Uppskattat"}
                                                </span>
                                            </td>
                                        )}

                                        <td className="text-end">
                                            <button
                                                type="button"
                                                className="btn btn-sm border-0 scope31__edit-button"
                                                onClick={() => {
                                                    if (isGoodsTab) {
                                                        setExpandedPurchaseId(purchase.id);
                                                    }

                                                    onEdit(purchase.id);
                                                }}
                                            disabled={isSaving || isRowEditing || isQuantityPurchase}
                                            aria-label={
                                                isQuantityPurchase
                                                    ? "Redigering av inköp i styck är ännu inte tillgänglig"
                                                    : `Redigera ${purchaseName}`
                                            }
                                            title={
                                                isQuantityPurchase
                                                    ? "Redigering av inköp i styck är ännu inte tillgänglig"
                                                    : "Redigera"
                                            }
                                            >
                                                <Pencil size={18} aria-hidden="true" />
                                            </button>
                                        </td>
                                    </tr>

                                    {/* The form replaces the details in the same row. */}
                                    {isExpanded && (
                                        <tr
                                            className={
                                                isEditing || isEditingAllocation
                                                    ? "scope31__details-row scope31__details-row--editing"
                                                    : "scope31__details-row"
                                            }
                                        >
                                            <td colSpan={7}>
                                                {isEditing ? (
                                                    editForm
                                                ) : isEditingAllocation ? (
                                                    allocationForm
                                                ) : (
                                                    <PurchaseDetails
                                                        purchase={purchase}
                                                        canEditAllocation={canEditAllocation && Boolean(data.supplierId)}
                                                        onEditAllocation={() => onEditAllocation(purchase.id)}
                                                    />
                                                )}
                                            </td>
                                        </tr>
                                    )}
                                </Fragment>
                            );
                        })}
                    </tbody>
                </table>
            </div>
        </div>
    );
}