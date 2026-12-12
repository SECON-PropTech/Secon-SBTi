import { createPortal } from "react-dom";

type Props = {
    title: string;
    body: string;
    confirmText: string;
    isWorking: boolean;
    onCancel: () => void;
    onConfirm: () => void;
};

// A yes or no modal 
function ConfirmDialog({ title, body, confirmText, isWorking, onCancel, onConfirm }: Props) {
    return createPortal(
        <div className="users-dialog-backdrop" onClick={onCancel}>
            {/* without stop propagation a click inside the box would close it */}
            <div
                className="users-dialog"
                role="dialog"
                aria-modal="true"
                aria-label={title}
                onClick={(event) => event.stopPropagation()}>

                <h2 className="users-dialog-title">{title}</h2>
                <p className="users-dialog-body">{body}</p>

                <div className="users-dialog-actions">
                    <button type="button" className="users-ghost-button" onClick={onCancel} disabled={isWorking}>
                        Avbryt
                    </button>

                    <button type="button" className="users-danger-button" onClick={onConfirm} disabled={isWorking}>
                        {confirmText}
                    </button>
                </div>
            </div>
        </div>,
        document.body
    );
}

export default ConfirmDialog;
