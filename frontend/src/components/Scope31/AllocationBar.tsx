import type { Purchase } from "../../types/purchases";

type Allocation = NonNullable<Purchase["categories"]>[number];

// Six shades of blue, darkest first. Spread wide enough to tell two neighbouring
// segments apart at a glance.
const colors = ["#003076", "#0256a9", "#2b7ec9", "#51a3e0", "#80c4ed", "#bde5f9"];

// The API returns fractions, so 0.5 means 50 percent.
const percent = new Intl.NumberFormat("sv-SE", {
    style: "percent",
    maximumFractionDigits: 2,
});

/** The supplier's categories as one stacked bar with a legend under it. */
function AllocationBar({ categories }: { categories: Allocation[] }) {
    let offset = 0;
    const segments: (Allocation & { color: string; x: number; width: number })[] = [];

    for (const [index, category] of categories.entries()) {
        // Never let a bad sum push a segment outside the bar.
        const width = Math.max(0, Math.min(category.share * 100, 100 - offset));

        segments.push({
            ...category,
            color: colors[index % colors.length],
            x: offset,
            width,
        });

        offset += width;
    }

    return (
        <div className="min-w-0">
            <p className="scope31__bar-title">Kategorifördelning</p>

            <svg
                className="scope31__bar"
                viewBox="0 0 100 10"
                preserveAspectRatio="none"
                role="img"
                aria-label="Leverantörens kategorifördelning"
            >
                {segments.map((segment) => (
                    <rect
                        key={segment.purchaseCategoryId}
                        x={segment.x}
                        y={0}
                        width={segment.width}
                        height={10}
                        fill={segment.color}
                    />
                ))}
            </svg>

            <div className="scope31__bar-legend">
                {segments.length === 0 ? (
                    <span>Ingen fördelning</span>
                ) : (
                    segments.map((segment) => (
                        <span key={segment.purchaseCategoryId} className="scope31__bar-item">
                            <span
                                className="scope31__bar-swatch"
                                style={{ backgroundColor: segment.color }}
                                aria-hidden="true"
                            />
                            <span>
                                {segment.name}{" "}
                                <span className="scope31__bar-value">{percent.format(segment.share)}</span>
                            </span>
                        </span>
                    ))
                )}
            </div>
        </div>
    );
}

export default AllocationBar;
