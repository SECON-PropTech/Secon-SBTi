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
        <section aria-labelledby="annual-summary-heading" aria-busy={report === null && !error}>
            <h2 id="annual-summary-heading">Årssammanställning {year}</h2>
            <p>Endast inköp som är sparade i databasen ingår.</p>
            {error ? <p role="alert">{error}</p> : report === null || report.year !== Number(year) ? (
                <p>Hämtar årsrapport...</p>
            ) : (
                <>
                    <div className="scope31__table-scroll">
                        <table>
                            <caption>Summerade inköp {report.periodFrom} – {report.periodTo}</caption>
                            <thead><tr><th>Typ</th><th>Enhet</th><th>Registreringar</th><th>Summa</th></tr></thead>
                            <tbody>
                                {report.goods.length === 0 && <tr><th scope="row">Varor</th><td>–</td><td>0</td><td>Inga registreringar</td></tr>}
                                {report.goods.map((total) => (
                                    <tr key={total.unit}>
                                        <th scope="row">Varor</th>
                                        <td>{total.unit === "sek" ? "SEK" : total.unit}</td>
                                        <td>{total.count}</td>
                                        <td>{total.value.toLocaleString("sv-SE", { maximumFractionDigits: 2 })}</td>
                                    </tr>
                                ))}
                                <tr>
                                    <th scope="row">Tjänster</th><td>SEK</td><td>{report.services.count}</td>
                                    <td>{report.services.count === 0 ? "Inga registreringar" : report.services.value.toLocaleString("sv-SE", { maximumFractionDigits: 2 })}</td>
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
