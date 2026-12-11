type SummaryItem = {
    label: string;
    value: string;
};

type Props = {
    items: SummaryItem[];
};

// Displays a shared summary of key import information.
function ImportSummary({ items }: Props) {
    return (
        <div className="imports-summary">
            {items.map((item) => (
                <div className="imports-summary-card" key={item.label}>
                    <span className="imports-summary-label">
                        {item.label}
                    </span>

                    <span className="imports-summary-value">
                        {item.value}
                    </span>
                </div>
            ))}
        </div>
    );
}

export default ImportSummary;