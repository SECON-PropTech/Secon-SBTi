import { createPortal } from "react-dom";
import { CircleCheck, X } from "lucide-react";

type Props = {
    title: string;
    description?: string;
    onClose: () => void;
};

// The card in the bottom right corner
function Toast({ title, description, onClose }: Props) {
    return createPortal(
        <div className="users-toast" role="status">
            <span className="users-toast-icon">
                <CircleCheck size={16}/>
            </span>

            <div className="users-toast-text">
                <p className="users-toast-title">{title}</p>
                {description !== undefined && <p className="users-toast-description">{description}</p>}
            </div>

            <button type="button" className="users-icon-button" aria-label="Stäng" onClick={onClose}>
                <X size={16}/>
            </button>
        </div>,
        document.body
    );
}

export default Toast;
