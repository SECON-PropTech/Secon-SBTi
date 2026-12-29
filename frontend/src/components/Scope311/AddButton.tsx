import { Plus } from "lucide-react";
import Tooltip from "./Tooltip";
import { NO_EDIT_MESSAGE } from "../../utils/noPermission";


type Props = {
    text: string;
    onClick: () => void;
    warning?: boolean;
    disabled?: boolean;
};

//a dashed "+ Lägg till" button for a value that is missing
function AddButton({ text, onClick, warning = false, disabled = false}: Props) {
    const button = (
        <button
            type="button"
            disabled={disabled}
            className={warning ? "energy-add-button energy-add-button-warning" : "energy-add-button"}
            onClick={(event) => {
                event.stopPropagation();
                onClick();
            }}>
            <Plus size={14}/> {text}
        </button>
    );

    return disabled ? <Tooltip text={NO_EDIT_MESSAGE}>{button}
    </Tooltip> : button;
}

export default AddButton;
