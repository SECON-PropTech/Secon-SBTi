import { Fragment, type ReactNode } from "react";
import { Check, ChevronRight, Pencil, X } from "lucide-react";

import type { SupplierOption } from "../../Services/suppliersService";
import type { DemoPurchase, PurchaseType } from "../../types/purchases";
import { formatDate, formatNumber } from "../../utils/format";
import AddButton from "../Scope311/AddButton";
import Tooltip from "../Scope311/Tooltip";
import AllocationBar from "./AllocationBar";
import MissingIcon from "./MissingIcon";
import {
    AccountField,
    AmountField,
    CommentField,
    DateField,
    NameField,
    QualitySwitch,
    SupplierField,
    type PurchaseEdit,
} from "./PurchaseRowFields";

/** Data and actions provided by Scope31Overview. */
type PurchaseTableProps = {
    purchases: DemoPurchase[];
    suppliers: SupplierOption[] | null;
    activeTab: PurchaseType;
    expandedIds: Set<string>;
    onToggleDetails: (id: string) => void;
    isSaving: boolean;
    canEdit: boolean;
    onEdit: (id: string) => void;
    onCancel: () => void;
    editingPurchaseId: string | null;
    savedId: string | null;
    edit: PurchaseEdit;
    saveError: string;
    renderAllocation: (purchase: DemoPurchase) => ReactNode;
    allocationEditingId: string | null;
    allocationForm: ReactNode;
    grouped?: boolean;
};

/** Displays purchases with expandable details for goods. */
export default function PurchaseTable({
    purchases,
    suppliers,
    activeTab,
    expandedIds,
    onToggleDetails,
    isSaving,
    canEdit,
    onEdit,
    onCancel,
    editingPurchaseId,
    savedId,
    edit,
    saveError,
    renderAllocation,
    allocationEditingId,
    allocationForm,
    grouped = false,
}: PurchaseTableProps) {
    const isGoodsTab = activeTab === "goods";

    // Multiple purchase rows can use the same supplier.
    const supplierNames = new Map(
        (suppliers ?? []).map((supplier) => [supplier.id, supplier.name])
    );

    return (
        <div
            className={grouped ? "table-responsive scope31__table-scroll scope31__supplier-scroll" : "table-responsive scope31__table-scroll"}
            role="region"
            aria-label="Registrerade inköp"
            tabIndex={0}
        >
            <table className="table align-middle mb-0">
                <thead className="scope31__table-header">
                    <tr>
                        {isGoodsTab && (
                            <th scope="col" className="scope31__chevron-cell">
                                <span className="visually-hidden">Detaljer</span>
                            </th>
                        )}
                        <th scope="col">Datum</th>
                        <th scope="col">{isGoodsTab ? "Vara" : "Tjänst"}</th>
                        <th scope="col">Leverantör</th>
                        <th scope="col">Konto</th>
                        <th scope="col" className="text-end">Belopp</th>
                        {!isGoodsTab && <th scope="col">Datakvalitet</th>}
                        <th scope="col" className="text-end scope31__actions-cell">
                            Åtgärder
                        </th>
                    </tr>
                </thead>

                <tbody>
                    {purchases.map((purchase) => {
                        const { data } = purchase;
                        const isQuantityPurchase = isGoodsTab && purchase.unit === "st";
                        const isExpanded = isGoodsTab && expandedIds.has(purchase.id);
                        const isEditing = editingPurchaseId === purchase.id;
                        const isEditingAllocation = allocationEditingId === purchase.id;
                        const isRowEditing =
                            editingPurchaseId !== null || allocationEditingId !== null;
                        const purchaseName = data.name || (isGoodsTab ? "vara" : "tjänst");
                        const detailsAction = isExpanded ? "Dölj detaljer" : "Visa detaljer";
                        const isMeasured = data.measurementQuality === "measured";

                        const supplierName =
                            suppliers === null
                                ? "–"
                                : supplierNames.get(data.supplierId) ?? "Okänd leverantör";

                        const rowClasses = ["scope31__purchase-row"];
                        if (isExpanded) { rowClasses.push("scope31__row-open"); }
                        if (isEditing || isEditingAllocation) { rowClasses.push("scope31__row-editing"); }
                        if (savedId === purchase.id) { rowClasses.push("scope31__row-saved"); }

                        return (
                            <Fragment key={purchase.id}>
                                <tr
                                    id={grouped ? `purchase:${purchase.id}` : undefined}
                                    className={rowClasses.join(" ")}
                                    onClick={isGoodsTab && !isRowEditing ? (event) => {
                                        if (event.target instanceof Element && event.target.closest("button")) {
                                            return;
                                        }

                                        onToggleDetails(purchase.id);
                                    } : undefined}
                                >
                                    {isGoodsTab && (
                                        <td className="scope31__chevron-cell">
                                            <button
                                                type="button"
                                                className="btn btn-sm border-0 scope31__edit-button"
                                                onClick={() => onToggleDetails(purchase.id)}
                                                disabled={isRowEditing}
                                                aria-expanded={isExpanded}
                                                aria-label={`${detailsAction} för ${purchaseName}`}
                                            >
                                                <ChevronRight
                                                    size={18}
                                                    className="scope31__chevron"
                                                    aria-hidden="true"
                                                />
                                            </button>
                                        </td>
                                    )}

                                    {isEditing ? (
                                        <>
                                            <td>
                                                <DateField edit={edit} onCancel={onCancel} disabled={isSaving} />
                                            </td>

                                            <td>
                                                <NameField
                                                    edit={edit}
                                                    onCancel={onCancel}
                                                    disabled={isSaving}
                                                    required={!isGoodsTab}
                                                />
                                            </td>

                                            <td className="scope31__supplier-cell">
                                                <SupplierField
                                                    edit={edit}
                                                    onCancel={onCancel}
                                                    disabled={isSaving}
                                                    suppliers={suppliers}
                                                />
                                            </td>

                                            <td>
                                                <AccountField edit={edit} onCancel={onCancel} disabled={isSaving} />
                                            </td>

                                            <td className="text-end">
                                                <AmountField edit={edit} onCancel={onCancel} disabled={isSaving} />
                                            </td>
                                        </>
                                    ) : (
                                        <>
                                            <td className="text-nowrap">
                                                {formatDate(data.transactionDate)}
                                            </td>

                                            <td>
                                                {data.name || (canEdit ? (
                                                    <AddButton
                                                        text={`Lägg till ${isGoodsTab ? "vara" : "tjänst"}`}
                                                        onClick={() => onEdit(purchase.id)}
                                                    />
                                                ) : <MissingIcon label={isGoodsTab ? "Varunamn saknas" : "Tjänstenamn saknas"} />)}
                                            </td>

                                            <td className="scope31__supplier-cell">
                                                {data.supplierId
                                                    ? supplierName
                                                    : <MissingIcon label="Leverantör saknas" />}
                                            </td>

                                            <td>
                                                {data.accountNo || <MissingIcon label="Konto saknas" />}
                                            </td>

                                            <td className="text-end text-nowrap scope31__amount">
                                                {Number(data.amount) === 0 ? (
                                                    <MissingIcon
                                                        label={isQuantityPurchase ? "Antal saknas" : "Belopp saknas"}
                                                    />
                                                ) : (
                                                    <>
                                                        {formatNumber(Number(data.amount))}
                                                        {isGoodsTab && (isQuantityPurchase ? " st" : " SEK")}
                                                    </>
                                                )}
                                            </td>
                                        </>
                                    )}

                                    {!isGoodsTab && (
                                        <td>
                                            <span className={isMeasured ? "scope31__pill scope31__pill-green" : "scope31__pill"}>
                                                {isMeasured ? "Verifierad" : "Uppskattad"}
                                            </span>
                                        </td>
                                    )}

                                    <td className="text-end scope31__actions-cell">
                                        {isEditing ? (
                                            <div className="d-flex justify-content-end gap-1">
                                                <button
                                                    type="button"
                                                    className="btn btn-sm scope31__primary"
                                                    disabled={!edit.canSave || isSaving}
                                                    onClick={edit.save}
                                                >
                                                    <Check size={14} aria-hidden="true" />
                                                    {isSaving ? "Sparar..." : "Spara"}
                                                </button>

                                                <button
                                                    type="button"
                                                    className="btn btn-sm border-0 scope31__edit-button"
                                                    aria-label="Avbryt"
                                                    disabled={isSaving}
                                                    onClick={onCancel}
                                                >
                                                    <X size={16} aria-hidden="true" />
                                                </button>
                                            </div>
                                        ) : (
                                            <Tooltip
                                                text={!canEdit
                                                    ? "Du saknar behörighet att redigera inköp"
                                                    : isQuantityPurchase
                                                    ? "Redigering av inköp i styck är ännu inte tillgänglig"
                                                    : "Redigera inköp"}
                                            >
                                                <button
                                                    type="button"
                                                    className="btn btn-sm border-0 scope31__edit-button"
                                                    onClick={() => onEdit(purchase.id)}
                                                    disabled={!canEdit || isSaving || isRowEditing || isQuantityPurchase}
                                                    aria-label={isQuantityPurchase
                                                        ? "Redigering av inköp i styck är ännu inte tillgänglig"
                                                        : `Redigera ${purchaseName}`}
                                                >
                                                    <Pencil size={18} aria-hidden="true" />
                                                </button>
                                            </Tooltip>
                                        )}
                                    </td>
                                </tr>

                                {isExpanded && (
                                    <tr
                                        className={isEditing || isEditingAllocation
                                            ? "scope31__details-row scope31__row-editing"
                                            : "scope31__details-row"}
                                    >
                                        <td />
                                        <td colSpan={6}>
                                            <div className="scope31__details-grid">
                                                <dl className="scope31__details">
                                                    <div>
                                                        <dt>Datakvalitet</dt>
                                                        <dd>
                                                            {isEditing ? (
                                                                <QualitySwitch edit={edit} disabled={isSaving} />
                                                            ) : (
                                                                <span className={isMeasured ? "scope31__pill scope31__pill-green" : "scope31__pill"}>
                                                                    {isMeasured ? <Check size={12} /> : <span aria-hidden="true">≈</span>}
                                                                    {isMeasured ? "Verifierad" : "Uppskattad"}
                                                                </span>
                                                            )}
                                                        </dd>
                                                    </div>

                                                    <div className="scope31__details-comment">
                                                        <dt>Kommentar</dt>
                                                        <dd>
                                                            {isEditing ? (
                                                                <CommentField
                                                                    edit={edit}
                                                                    onCancel={onCancel}
                                                                    disabled={isSaving}
                                                                />
                                                            ) : (
                                                                data.comment.trim() || (
                                                                    <span className="text-secondary fst-italic">Ingen kommentar</span>
                                                                )
                                                            )}
                                                        </dd>
                                                    </div>
                                                </dl>

                                                {!grouped && <AllocationBar categories={purchase.categories ?? []} />}
                                            </div>

                                            {!grouped && (isEditingAllocation ? allocationForm : renderAllocation(purchase))}

                                            {isEditing && saveError && (
                                                <div className="alert alert-danger mt-3 mb-0">{saveError}</div>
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
    );
}
