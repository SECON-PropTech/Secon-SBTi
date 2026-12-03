import type { DemoPurchase } from "../../types/purchases";
import SupplierAllocationList from "./SupplierAllocationList";

type PurchaseDetailsProps = {
    purchase: DemoPurchase;
    canEditAllocation: boolean;
    onEditAllocation: () => void;
};

/** Shows the selected purchase and its supplier's category allocation. */
export default function PurchaseDetails({ purchase, canEditAllocation, onEditAllocation }: PurchaseDetailsProps) {
    const { data } = purchase;
    const categories = purchase.categories ?? [];

    return (
        <div className="row g-3 px-3 py-2">
            <section className="col-12 col-md-6">
                <h3 className="h6">Inköpsuppgifter</h3>

                <dl className="mb-0">
                    <dt>Datakvalitet</dt>
                    <dd>
                        {data.measurementQuality === "measured"
                            ? "Uppmätt"
                            : "Uppskattat"}
                    </dd>

                    <dt>Kommentar</dt>
                    <dd className="mb-0">
                        {data.comment.trim() || "Ingen kommentar"}
                    </dd>
                </dl>
            </section>
            
            <section className="col-12 col-md-6">
                <h3 className="h6">Leverantörens kategorifördelning</h3>
                <SupplierAllocationList allocations={categories} />
                <button
                    type="button"
                    className="btn scope31__secondary mt-3"
                    disabled={!canEditAllocation}
                    onClick={onEditAllocation}
                >
                    Redigera leverantörens fördelning
                </button>
            </section>

        </div>
    );
}