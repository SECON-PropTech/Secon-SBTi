import type { ReactNode } from "react";
import { ChevronDown } from "lucide-react";

type Props = {
    title: string;
    count?: number;
    children: ReactNode;
};

// Displays a reusable collapsible section for import details.
function ImportDetails({ title, count, children }: Props) {
    return (
        <details className="imports-details">
            <summary>
                <span className="imports-details-title">
                    {title}
                </span>

                {count !== undefined && (
                    <span className="imports-details-count">
                        {count}
                    </span>
                )}

                <ChevronDown
                    size={20}
                    className="imports-details-chevron"
                    aria-hidden="true"
                />
            </summary>

            <div className="imports-details-content">
                {children}
            </div>
        </details>
    );
}

export default ImportDetails;