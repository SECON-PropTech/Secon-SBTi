import { useEffect, useState } from "react";
import { Info } from "lucide-react";

import { getAnnualPurchaseReport } from "../../Services/annualPurchaseReportService";
import type { AnnualPurchaseReport } from "../../types/annualPurchaseReport";
import Tooltip from "../Scope311/Tooltip";

export default function AnnualPurchaseSummary({ year }: { year: string }) {
    const [report, setReport] = useState<AnnualPurchaseReport | null>(null);
    const [error, setError] = useState("");

    useEffect(() => {
        const controller = new AbortController();
        getAnnualPurchaseReport(year, controller.signal)
            .then((data) => {
                if (!controller.signal.aborted) setReport(data);
            })
            .catch((cause) => {
                if (!controller.signal.aborted) setError(cause instanceof Error ? cause.message : "Kunde inte hämta årsrapporten.");
            });

        return () => controller.abort();
    }, [year]);


    const sum = (value: number) => value.toLocaleString("sv-SE", { maximumFractionDigits: 2 });

    // Purchases registered as a quantity cannot be added to an amount in kronor,
    // so only the "sek" row is part of the total.
    const goodsInKronor = report?.goods.find((total) => total.unit === "sek");

    return (
        <section className="scope31__summary-text" aria-busy={report === null && !error}>
            {error ? (
                <div className="alert alert-danger mb-0">{error}</div>
            ) : report === null || report.year !== Number(year) ? (
                <p className="text-secondary mb-0">Hämtar årsrapport...</p>
            ) : (
                <div>
                    <p className="small text-secondary mb-1 d-flex align-items-center gap-1">
                        Inköp ({year})
                        <Tooltip text="Endast sparade inköp ingår. För tjänster ingår bara perioder som helt ligger inom kalenderåret.">
                            <Info size={14} />
                        </Tooltip>
                    </p>

                    <p className="scope31__summary-total">
                        {sum((goodsInKronor?.value ?? 0) + report.services.value)} SEK
                    </p>

                    <div className="scope31__summary-parts">
                        <span>
                            Varor:{" "}
                            <strong>
                                {goodsInKronor ? `${sum(goodsInKronor.value)} SEK` : "Inga inköp"}
                            </strong>
                            {goodsInKronor ? ` ${goodsInKronor.count} inköp` : ""}
                        </span>

                        <span className="scope31__divider" aria-hidden="true" />

                        <span>
                            Tjänster:{" "}
                            <strong>
                                {report.services.count === 0 ? "Inga inköp" : `${sum(report.services.value)} SEK`}
                            </strong>
                            {report.services.count > 0 ? ` ${report.services.count} inköp` : ""}
                        </span>
                    </div>
                </div>
            )}
        </section>
    );
}
