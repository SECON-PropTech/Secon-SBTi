import type { SupplierAllocation } from "../../Services/suppliersService";


type SupplierAllocationListProps = {
    allocations: SupplierAllocation[];
};

const percent = new Intl.NumberFormat("sv-SE", {
    style: "percent",
    maximumFractionDigits: 2,
});

export default function SupplierAllocationList({
    allocations,
}: SupplierAllocationListProps) {
    if (allocations.length === 0) {
        return (
            <p className="text-secondary mb-0">
                Saknar kategorifördelning.
            </p>
        );
    }

    //API returns fractions. For example, 0.5 represents 50 percent.
    const total = allocations.reduce((sum, allocation) => sum + allocation.share, 0);

    return (
        <>
            <ul className="mb-2">
                {allocations.map((allocation) => (
                    <li key={allocation.purchaseCategoryId}>
                        {allocation.name} {percent.format(allocation.share)}
                    </li>
                ))}
            </ul>

            <p className="mb-0">
                <strong>Totalt</strong> {percent.format(total)}
            </p>
        </>
    );
}