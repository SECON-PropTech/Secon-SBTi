import type { ComponentProps } from "react";
import { ChevronRight } from "lucide-react";
import type { DemoPurchase } from "../../types/purchases";
import { formatNumber } from "../../utils/format";
import AllocationBar from "./AllocationBar";
import PurchaseTable from "./PurchaseTable";

type Props = ComponentProps<typeof PurchaseTable> & {
    groups: ReadonlyMap<string, DemoPurchase[]>;
    draftId: string;
    isFiltered: boolean;
};

/** summarize the visible purchases by supplier and reuses the purchase editor in each of the groups. */
export default function SupplierPurchaseGroups({ groups, draftId, isFiltered, ...table }: Props) {
    const draft = table.purchases.find((purchase) => purchase.id === draftId);
    const locked = table.isSaving || table.editingPurchaseId !== null ||
        table.allocationEditingId !== null;
    const names = new Map(table.suppliers?.map(({ id, name }) => [id, name]));

    return (
        <div>
            {draft && (
                <div className="mb-2">
                    <PurchaseTable {...table} purchases={[draft]} />
                </div>
            )}
            {Array.from(groups, ([id, purchases]) => {
                const first = purchases[0];
                const open = table.expandedIds.has(id);
                const editingAllocation = purchases.some((row) => row.id === table.allocationEditingId);
                const totals = new Map<"sek" | "st", number>();
                for (const purchase of purchases) {
                    const unit = purchase.unit ?? "sek";
                    totals.set(unit, (totals.get(unit) ?? 0) + Number(purchase.data.amount));
                }

                return (
                    <section key={id} id={id} className="border rounded mb-2">
                        <button
                            type="button"
                            className={"btn scope31__supplier-summary w-100 d-flex flex-wrap align-items-center gap-2 text-start" +
                                (open ? " scope31__row-open" : "")}
                            aria-expanded={open}
                            disabled={locked}
                            onClick={() => table.onToggleDetails(id)}
                        >
                            <ChevronRight className="scope31__chevron" size={18} aria-hidden="true" />
                            <strong>{names.get(first.data.supplierId) ?? "Okänd leverantör"}</strong>
                            <span className="text-secondary">
                                {purchases.length} {isFiltered ? "visade inköp" : "inköp"}
                            </span>
                            <span className="ms-auto d-flex flex-wrap gap-3">
                                {(["sek", "st"] as const).map((unit) => {
                                    const total = totals.get(unit);
                                    return total === undefined ? null : (
                                        <span key={unit} className="fw-semibold">
                                            {formatNumber(total)} {unit === "sek" ? "SEK" : "st"}
                                        </span>
                                    );
                                })}
                            </span>
                        </button>

                        {open && (
                            <div className="p-3">
                                <div
                                    id={`allocation:${first.data.supplierId}`}
                                    className="scope31__supplier-allocation"
                                >
                                    <AllocationBar categories={first.categories ?? []} />
                                    {editingAllocation ? table.allocationForm : table.renderAllocation(first)}
                                </div>
                                <PurchaseTable {...table} purchases={purchases} grouped />
                            </div>
                        )}
                    </section>
                );
            })}
        </div>
    );
}
