import { useState, type SubmitEvent } from "react";
import { createPortal } from "react-dom";
import NameField from "./NameField";
import { createProductGroup } from "../../Services/productGroupService";
import { findNameError } from "../../utils/nameRules";

type Props = {
    existingNames: string[];
    onClose: () => void;
    onSaved: (name: string) => void;
};

// Adds a product group
function ProductGroupDialog({ existingNames, onClose, onSaved }: Props) {
    const [name, setName] = useState("");
    const [nameError, setNameError] = useState<string | null>(null);
    const [saveError, setSaveError] = useState<string | null>(null);
    const [isSaving, setIsSaving] = useState(false);

    function handleClose() {
        if (!isSaving) onClose();
    }

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
        event.preventDefault();

        const error = findNameError(name, existingNames);
        setNameError(error);
        setSaveError(null);

        if (error !== null) return;

        setIsSaving(true);

        try {
            await createProductGroup(name.trim());
            onSaved(name.trim());
        } catch (error) {
            setSaveError((error as Error).message);
            setIsSaving(false);
        }
    }

    return createPortal(
        <div className="users-dialog-backdrop" onClick={handleClose}>
            {/* without stopPropagation a click inside the box would close it */}
            <div
                className="users-dialog"
                role="dialog"
                aria-modal="true"
                aria-labelledby="group-dialog-title"
                onClick={(event) => event.stopPropagation()}>

                <form onSubmit={handleSubmit} noValidate>
                    <h2 id="group-dialog-title" className="users-dialog-title">Lägg till produktgrupp</h2>
                    <p className="users-dialog-body">Gruppen kan sedan väljas för produkter i 3.11 och 3.12.</p>

                    {saveError !== null && <div className="alert alert-danger" role="alert">{saveError}</div>}

                    <NameField
                        id="group-name"
                        label="Namn"
                        value={name}
                        error={nameError}
                        autoFocus
                        disabled={isSaving}
                        onChange={(value) => {
                            setName(value);
                            setNameError(null);
                        }}/>

                    <div className="users-dialog-actions">
                        <button type="button" className="users-ghost-button" onClick={handleClose} disabled={isSaving}>
                            Avbryt
                        </button>

                        <button type="submit" className="users-primary-button" disabled={isSaving}>
                            {isSaving ? "Sparar ..." : "Spara"}
                        </button>
                    </div>
                </form>
            </div>
        </div>,
        document.body
    );
}

export default ProductGroupDialog;
