import { CircleCheckBig, EqualApproximately, Fuel } from "lucide-react";
import type { VehicleUsage } from "../../types/vehicle";
import { formatDate, formatNumber } from "../../utils/format";
import { sourceName } from "../../utils/vehicleUsage";

type Props = {
    rows: VehicleUsage[];
    year: number;
};

// The fuel rows behind the totals of one vehicle
function FuelRows({ rows, year }: Props) {
    return (
        <>
            <div className="energy-sales-header">
                <Fuel size={16}/>
                <h3 className="energy-sales-title">Drivmedel {year}</h3>
            </div>

            {rows.length === 0 ? (
                <p className="text-secondary small mb-0">Inget drivmedel registrerat för {year}.</p>
            ) : (
                <table className="energy-sales-table">
                    <thead>
                        <tr>
                            <th>Datum</th>
                            <th>Drivmedel</th>
                            <th className="text-end">Mängd</th>
                            <th>Datakvalitet</th>
                            <th>Källa</th>
                            <th>Kommentar</th>
                        </tr>
                    </thead>

                    <tbody>
                        {rows.map((row) => {
                            const isMeasured = row.measurementQuality === "measured";

                            return (
                                <tr key={row.id}>
                                    <td className="text-nowrap">{formatDate(row.date)}</td>
                                    <td>
                                        {row.fuelType}
                                        {row.energyOrigin !== null && (
                                            <div className="small text-secondary">Ursprung: {row.energyOrigin}</div>
                                        )}
                                    </td>
                                    <td className="text-end fw-semibold text-nowrap">{formatNumber(row.value)} {row.unit}</td>
                                    <td>
                                        <span className="energy-sales-quality">
                                            {isMeasured ? <CircleCheckBig size={14}/> : <EqualApproximately size={14}/>}
                                            {isMeasured ? "Verifierad" : "Uppskattad"}
                                        </span>
                                    </td>
                                    <td>{sourceName(row.sourceSystem)}</td>
                                    <td className="text-break">
                                        {row.comment ?? <span className="energy-no-comment">Ingen kommentar</span>}
                                    </td>
                                </tr>
                            );
                        })}
                    </tbody>
                </table>
            )}
        </>
    );
}

export default FuelRows;
