import { CircleCheck, Pencil } from "lucide-react";

import type { DemoPurchase } from "../../types/purchases";
import Tooltip from "../Scope311/Tooltip";
import AllocationBar from "./AllocationBar";

type PurchaseDetailsProps = {
    purchase: DemoPurchase;
    canEditAllocation: boolean;
    onEditAllocation: () => void;
};

// The API returns fractions, so 0.5 means 50 percent.
const percent = new Intl.NumberFormat("sv-SE", {
    style: "percent",
    maximumFractionDigits: 2,
});

/** The allocation line. Shown both while reading and while editing the row. */
export function PurchaseAllocation({ purchase, canEditAllocation, onEditAllocation }: PurchaseDetailsProps) {
    const categories = purchase.categories ?? [];
    const total = categories.reduce((sum, category) => sum + category.share, 0);

    return (
        <div className="scope31__allocation">
            <span className="fw-semibold">Leverantörens kategorifördelning</span>

            <span className={"scope31__allocation-total" +
                (Math.abs(total - 1) < 1e-9 ? " scope31__allocation-sum-valid" : "")}>
                Totalt {percent.format(total)}
            </span>

            <Tooltip text="Redigera fördelning">
                <button
                    type="button"
                    className="btn btn-sm border-0 scope31__edit-button"
                    disabled={!canEditAllocation}
                    aria-label="Redigera leverantörens fördelning"
                    onClick={onEditAllocation}
                >
                    <Pencil size={14} aria-hidden="true" />
                </button>
            </Tooltip>
        </div>
    );
}

export default function PurchaseDetails({ purchase, canEditAllocation, onEditAllocation }: PurchaseDetailsProps) {
    const { data } = purchase;
    const isMeasured = data.measurementQuality === "measured";

    return (
        <div>
            <div className="scope31__details-grid">
                <dl className="scope31__details">
                    <div>
                        <dt>Datakvalitet</dt>
                        <dd>
                            <span className={isMeasured ? "scope31__pill scope31__pill-green" : "scope31__pill"}>
                                {isMeasured ? <CircleCheck size={12} /> : <span aria-hidden="true">≈</span>}
                                {isMeasured ? "Verifierad" : "Uppskattad"}
                            </span>
                        </dd>
                    </div>

                    <div className="scope31__details-comment">
                        <dt>Kommentar</dt>
                        <dd>
                            {data.comment.trim() || (
                                <span className="text-secondary fst-italic">Ingen kommentar</span>
                            )}
                        </dd>
                    </div>
                </dl>

                <AllocationBar categories={purchase.categories ?? []} />
            </div>

            <PurchaseAllocation
                purchase={purchase}
                canEditAllocation={canEditAllocation}
                onEditAllocation={onEditAllocation}
            />
        </div>
    );
}

