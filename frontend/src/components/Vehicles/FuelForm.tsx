import { useId } from "react";
import type { FormEvent, KeyboardEvent } from "react";
import { Check } from "lucide-react";
import type { VehicleUsageDraft } from "../../types/vehicle";
import { changeFuelType, energyOrigins, findUsageErrors, fuelTypes, sourceNames, unitFor } from "../../utils/vehicleUsage";
import NumberField from "../Scope311/NumberField";

type Props = {
    draft: VehicleUsageDraft;
    isSaving: boolean;
    onChange: (draft: VehicleUsageDraft) => void;
    onSave: () => void;
    onCancel: () => void;
};

// The fields for one fuel row, both when it is added and changed
function FuelForm({ draft, isSaving, onChange, onSave, onCancel }: Props) {
    const id = useId();
    const errors = findUsageErrors(draft);
    const canSave = !isSaving && Object.keys(errors).length === 0;
    const unit = unitFor(draft.fuelType);

    function handleSubmit(event: FormEvent) {
        event.preventDefault();
        if (canSave) {
            onSave();
        }
    }

    function handleKeyDown(event: KeyboardEvent) {
        //a save that is on its way can't be cancelled
        if (event.key === "Escape" && !isSaving) {
            event.preventDefault();
            onCancel();
        }
    }

    return (
        <form className="row g-3 py-2" onSubmit={handleSubmit} onKeyDown={handleKeyDown}>
            <div className="col-auto">
                <label className="energy-new-label" htmlFor={id + "date"}>Datum</label>
                <input id={id + "date"} type="date"
                    className={"form-control form-control-sm energy-field energy-sales-date-field" + (errors.date ? " energy-field-error" : "")}
                    value={draft.date}
                    onChange={(event) => onChange({ ...draft, date: event.target.value })}/>
                {errors.date && <div className="small text-danger mt-1">{errors.date}</div>}
            </div>

            <div className="col-auto">
                <label className="energy-new-label" htmlFor={id + "fuel"}>Drivmedel</label>
                <select id={id + "fuel"} autoFocus
                    className={"form-select form-select-sm energy-field" + (errors.fuelType ? " energy-field-missing" : "")}
                    value={draft.fuelType}
                    onChange={(event) => onChange(changeFuelType(draft, event.target.value))}>
                    {/* Can't be chosen again, a row always has a fuel */}
                    <option value="" disabled>Välj drivmedel</option>
                    {fuelTypes.map((fuel) => <option key={fuel} value={fuel}>{fuel}</option>)}
                </select>
            </div>

            <div className="col-auto">
                <span className="energy-new-label" aria-hidden="true">Mängd</span>
                {/* The error waits until something is typed, an empty field already says Saknas */}
                <NumberField label="Mängd" unit={draft.fuelType === "" ? "" : unit} value={draft.value}
                    error={draft.value.trim() === "" ? undefined : errors.value}
                    onChange={(value) => onChange({ ...draft, value })}/>
            </div>

            {draft.fuelType === "El" && (
                <div className="col-auto">
                    <label className="energy-new-label" htmlFor={id + "origin"}>Elens ursprung</label>
                    <select id={id + "origin"} className="form-select form-select-sm energy-field"
                        value={draft.energyOrigin}
                        onChange={(event) => onChange({ ...draft, energyOrigin: event.target.value })}>
                        {energyOrigins.map((origin) => <option key={origin} value={origin}>{origin}</option>)}
                    </select>
                </div>
            )}

            <div className="col-auto">
                <label className="energy-new-label" htmlFor={id + "quality"}>Datakvalitet</label>
                <select id={id + "quality"} className="form-select form-select-sm energy-field"
                    value={draft.measurementQuality}
                    onChange={(event) => onChange({
                        ...draft, measurementQuality: event.target.value === "measured" ? "measured" : "estimated" })}>
                    <option value="measured">Verifierad</option>
                    <option value="estimated">Uppskattad</option>
                </select>
            </div>

            <div className="col-auto">
                <label className="energy-new-label" htmlFor={id + "source"}>Källa</label>
                <select id={id + "source"} className="form-select form-select-sm energy-field"
                    value={draft.sourceSystem}
                    onChange={(event) => onChange({ ...draft, sourceSystem: event.target.value })}>
                    {Object.entries(sourceNames).map(([source, name]) => <option key={source} value={source}>{name}</option>)}
                </select>
            </div>

            <div className="col-12">
                <label className="energy-new-label" htmlFor={id + "comment"}>Kommentar (valfri)</label>
                <input id={id + "comment"} type="text" aria-describedby={id + "help"}
                    className={"form-control form-control-sm energy-field" + (errors.comment ? " energy-field-error" : "")}
                    value={draft.comment}
                    onChange={(event) => onChange({ ...draft, comment: event.target.value })}/>
                {errors.comment && <div className="small text-danger mt-1">{errors.comment}</div>}
                <div id={id + "help"} className="small text-secondary mt-1">
                    Tjänstebil? Ange bara {unit} för körning i tjänsten och förklara andelen här,
                    t.ex. ”60 % av 100 {unit}”.
                </div>
            </div>

            <div className="col-12 d-flex justify-content-end gap-2">
                <button type="button" className="btn btn-sm btn-outline-secondary" disabled={isSaving} onClick={onCancel}>
                    Avbryt
                </button>
                <button type="submit" className="btn btn-sm energy-save-button d-inline-flex align-items-center gap-1" disabled={!canSave}>
                    <Check size={16}/> {isSaving ? "Sparar ..." : "Spara"}
                </button>
            </div>
        </form>
    );
}

export default FuelForm;
