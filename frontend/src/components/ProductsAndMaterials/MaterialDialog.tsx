import { useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import type { Material, Treatment } from "../../types/material";
import NameField from "./NameField";
import { createMaterial, createTreatment } from "../../Services/materialService";
import { findNameError } from "../../utils/nameRules";

type Props = {
    materials: Material[];
    treatments: Treatment[];
    onClose: () => void;
    onTreatmentCreated: (treatment: Treatment) => void;
    onSaved: (message: string) => void;
};

//Adds a material. The treatment is picked in the list or written as a new one.
function MaterialDialog({ materials, treatments, onClose, onTreatmentCreated, onSaved }: Props) {
    const [name, setName] = useState("");
    const [treatmentId, setTreatmentId] = useState("");
    const [newTreatment, setNewTreatment] = useState("");

    const [nameError, setNameError] = useState<string | null>(null);
    const [treatmentError, setTreatmentError] = useState<string | null>(null);
    const [newTreatmentError, setNewTreatmentError] = useState<string | null>(null);
    const [saveError, setSaveError] = useState<string | null>(null);
    const [isSaving, setIsSaving] = useState(false);

    // A new treatment is used instead of the one in the list, which is then locked
    const hasNewTreatment = newTreatment.trim() !== "";

    function handleClose() {
        if (!isSaving) onClose();
    }

    // Shows an error under every field that is wrong. True when everything can be saved.
    function validate(): boolean {
        const foundNameError = findNameError(name, materials.map((material) => material.name));
        const foundTreatmentError = !hasNewTreatment && treatmentId === "" ? "Välj en behandling." : null;
        const foundNewTreatmentError = hasNewTreatment
            ? findNameError(newTreatment, treatments.map((treatment) => treatment.name))
            : null;

        setNameError(foundNameError);
        setTreatmentError(foundTreatmentError);
        setNewTreatmentError(foundNewTreatmentError);

        return foundNameError === null && foundTreatmentError === null && foundNewTreatmentError === null;
    }

    // Returns the id of the treatment to save. A new treatment has to be created first.
    async function resolveTreatmentId(): Promise<string> {
        if (!hasNewTreatment) return treatmentId;

        const created = await createTreatment(newTreatment.trim());

        // Picked in the list from now on. If the material can't be saved, the user can try again
        // without creating the same treatment twice.
        onTreatmentCreated(created);
        setTreatmentId(created.id);
        setNewTreatment("");

        return created.id;
    }

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setSaveError(null);

        if (!validate()) return;

        setIsSaving(true);

        try {
            const savedTreatmentId = await resolveTreatmentId();
            await createMaterial(name.trim(), savedTreatmentId);
            onSaved(name.trim() + " tillagt");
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
                aria-labelledby="material-dialog-title"
                onClick={(event) => event.stopPropagation()}>

                <form onSubmit={handleSubmit} noValidate>
                    <h2 id="material-dialog-title" className="users-dialog-title">Lägg till material</h2>
                    <p className="users-dialog-body">Kontrollera namnet, det går inte att ändra efteråt.</p>

                    {saveError !== null && <div className="alert alert-danger" role="alert">{saveError}</div>}

                    <NameField
                        id="material-name"
                        label="Material"
                        value={name}
                        error={nameError}
                        autoFocus
                        disabled={isSaving}
                        onChange={(value) => {
                            setName(value);
                            setNameError(null);
                        }}/>

                    <div className="users-field">
                        <label className="users-label" htmlFor="material-treatment">Behandling</label>

                        <select
                            id="material-treatment"
                            className={treatmentError === null ? "form-select" : "form-select users-field-invalid"}
                            aria-invalid={treatmentError !== null}
                            value={treatmentId}
                            onChange={(event) => {
                                setTreatmentId(event.target.value);
                                setTreatmentError(null);
                            }}
                            disabled={isSaving || hasNewTreatment}>
                            <option value="" disabled hidden>Välj behandling</option>
                            {treatments.map((treatment) => (
                                <option key={treatment.id} value={treatment.id}>{treatment.name}</option>
                            ))}
                        </select>

                        {treatmentError !== null && <p className="users-field-error" role="alert">{treatmentError}</p>}
                    </div>

                    <NameField
                        id="new-treatment"
                        label="Ny behandling"
                        value={newTreatment}
                        error={newTreatmentError}
                        hint="Fyll i om behandlingen inte finns i listan."
                        disabled={isSaving}
                        onChange={(value) => {
                            setNewTreatment(value);
                            setNewTreatmentError(null);
                            setTreatmentError(null);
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

export default MaterialDialog;