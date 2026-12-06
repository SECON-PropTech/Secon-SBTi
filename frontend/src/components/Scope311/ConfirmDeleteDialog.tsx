import type { MaterialLine } from "../../types/materialLine";
import { formatDate, formatNumber } from "../../utils/format";

type Props = {
    line: MaterialLine;
    newTotal: number;
    isDeleting: boolean;
    onCancel: () => void;
    onDelete: () => void;
};

// Asks before a sales line is removed
function ConfirmDeleteDialog({ line, newTotal, isDeleting, onCancel, onDelete }: Props) {
    return (
        <>
            <div className="modal d-block" role="dialog">
                <div className="modal-dialog modal-dialog-centered">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h5 className="modal-title fs-5">Ta bort försäljning?</h5>
                        </div>

                        <div className="modal-body">
                            <p className="mb-0">
                                {formatDate(line.date)} med {formatNumber(line.quantity)} st tas bort.
                                Totalt antal blir {formatNumber(newTotal)} st.
                            </p>
                        </div>

                        <div className="modal-footer">
                            <button type="button" className="btn btn-outline-secondary"
                            onClick={onCancel} disabled={isDeleting}>
                                Avbryt
                            </button>

                            <button type="button" className="btn energy-delete-button"
                            onClick={onDelete} disabled={isDeleting}>
                                {isDeleting ? "Tar bort ..." : "Ta bort"}
                            </button>
                        </div>
                    </div>
                </div>
            </div>
            <div className="modal-backdrop show"></div>
        </>
    );
}

export default ConfirmDeleteDialog;
