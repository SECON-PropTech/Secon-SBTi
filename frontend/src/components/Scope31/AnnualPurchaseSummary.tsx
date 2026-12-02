import { useEffect, useState } from "react";
import { getAnnualPurchaseReport } from "../../Services/annualPurchaseReportService";
import type { AnnualPurchaseReport } from "../../types/annualPurchaseReport";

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

    return (
        <section className="scope31__table-panel" aria-labelledby="annual-summary-heading" aria-busy={report === null && !error}>
            <h2 id="annual-summary-heading" className="fs-4 fw-bold mb-3">Årssammanställning {year}</h2>
            <p>Endast inköp som är sparade i databasen ingår.</p>
            {error ? <p role="alert">{error}</p> : report === null || report.year !== Number(year) ? (
                <p>Hämtar årsrapport...</p>
            ) : (
                <>
                    <div className="table-responsive scope31__table-scroll" tabIndex={0}>
                        <table className="table align-middle mb-0">
                            <caption>Summerade inköp {report.periodFrom} – {report.periodTo}</caption>
                            <thead className="scope31__table-header"><tr><th scope="col">Typ</th><th scope="col">Enhet</th><th scope="col" className="text-end">Registreringar</th><th scope="col" className="text-end">Summa</th></tr></thead>
                            <tbody>
                                {report.goods.length === 0 && <tr><th scope="row">Varor</th><td>–</td><td className="text-end">0</td><td className="text-end">Inga registreringar</td></tr>}
                                {report.goods.map((total) => (
                                    <tr key={total.unit}>
                                        <th scope="row">Varor</th>
                                        <td>{total.unit === "sek" ? "SEK" : total.unit}</td>
                                        <td className="text-end">{total.count}</td>
                                        <td className="text-end scope31__amount">{total.value.toLocaleString("sv-SE", { maximumFractionDigits: 2 })}</td>
                                    </tr>
                                ))}
                                <tr>
                                    <th scope="row">Tjänster</th><td>SEK</td><td className="text-end">{report.services.count}</td>
                                    <td className="text-end scope31__amount">{report.services.count === 0 ? "Inga registreringar" : report.services.value.toLocaleString("sv-SE", { maximumFractionDigits: 2 })}</td>
                                </tr>
                            </tbody>
                        </table>
                    </div>
                    <p>För tjänster ingår endast perioder som helt ligger inom kalenderåret.</p>
                </>
            )}
        </section>
    );
}
