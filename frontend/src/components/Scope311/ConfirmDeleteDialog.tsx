import type { ReactNode } from "react";

type Props = {
    title: string;
    //says what is removed
    children: ReactNode;
    isDeleting: boolean;
    onCancel: () => void;
    onDelete: () => void;
};

// Asks before a row is removed
function ConfirmDeleteDialog({ title, children, isDeleting, onCancel, onDelete }: Props) {
    return (
        <>
            <div className="modal d-block" role="dialog">
                <div className="modal-dialog modal-dialog-centered">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h5 className="modal-title fs-5">{title}</h5>
                        </div>

                        <div className="modal-body">
                            <p className="mb-0">{children}</p>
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
