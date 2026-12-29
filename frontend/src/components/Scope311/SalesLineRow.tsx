import { CircleCheckBig, EqualApproximately, Pencil, Trash2 } from "lucide-react";
import type { MaterialLine } from "../../types/materialLine";
import { formatDate, formatNumber } from "../../utils/format";
import { NO_EDIT_MESSAGE } from "../../utils/noPermission";
import Tooltip from "./Tooltip";

type Props = {
    line: MaterialLine;
    canWrite: boolean;
    onEdit: () => void;
    onDelete: () => void;
};

//One sales line in the list under a product
function SalesLineRow({ line, canWrite, onEdit, onDelete }: Props) {
    const isMeasured = line.measurementQuality === "measured";

    return (
        <tr>
            <td>{formatDate(line.date)}</td>
            <td className="text-end fw-semibold">{formatNumber(line.quantity)}</td>

            {/* Quality of the quantity. Plain text*/}
            <td>
                <span className="energy-sales-quality">
                    {isMeasured ? <CircleCheckBig size={14}/> : <EqualApproximately size={14}/>}
                    {isMeasured ? "Verifierad" : "Uppskattad"}
                </span>
            </td>

            <td>
                {line.comment ?? <span className="energy-no-comment">Ingen kommentar</span>}
            </td>

            <td className="text-end">
            <Tooltip text={canWrite ? "Redigera försäljning" : NO_EDIT_MESSAGE}>
                    <button type="button" aria-label="Redigera försäljning" className="btn btn-sm energy-edit-button"
                    disabled={!canWrite} onClick={onEdit}>
                        <Pencil size={16}/>
                    </button>
                </Tooltip>

                <Tooltip text={canWrite ? "Ta bort försäljning" : NO_EDIT_MESSAGE}>
                    <button type="button" aria-label="Ta bort försäljning"
                    className="btn btn-sm energy-edit-button" disabled={!canWrite} onClick={onDelete}>
                        <Trash2 size={16}/>
                    </button>
                </Tooltip>

            </td>
        </tr>
    );
}

export default SalesLineRow;