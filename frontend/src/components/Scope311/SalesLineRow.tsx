import { CircleCheckBig, EqualApproximately, Pencil, Trash2 } from "lucide-react";
import type { MaterialLine } from "../../types/materialLine";
import { formatDate, formatNumber } from "../../utils/format";

type Props = {
    line: MaterialLine;
    onEdit: () => void;
    onDelete: () => void;
};

//One sales line in the list under a product
function SalesLineRow({ line, onEdit, onDelete }: Props) {
    const isMeasured = line.measurementQuality === "measured";

    return (
        <tr>
            <td>{formatDate(line.date)}</td>
            <td className="text-end fw-semibold">{formatNumber(line.quantity)}</td>

            {/* Quality of the quantity. Plain text*/}
            <td>
                <span className="energy-sales-quality">
                    {isMeasured ? <CircleCheckBig size={14}/> : <EqualApproximately size={14}/>}
                    {isMeasured ? "Verifierat" : "Uppskattat"}
                </span>
            </td>

            <td>
                {line.comment ?? <span className="energy-no-comment">Ingen kommentar</span>}
            </td>

            <td className="text-end">
                <button type="button" aria-label="Redigera försäljning" className="btn btn-sm energy-edit-button"
                onClick={onEdit}>
                    <Pencil size={16}/>
                </button>

                <button type="button" aria-label="Ta bort försäljning"
                className="btn btn-sm energy-edit-button" onClick={onDelete}>
                    <Trash2 size={16}/>
                </button>

            </td>
        </tr>
    );
}

export default SalesLineRow;