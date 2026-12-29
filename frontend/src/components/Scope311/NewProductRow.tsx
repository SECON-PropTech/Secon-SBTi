import { Calculator, Check, ChevronRight, Info, PackageCheck, TriangleAlert, X } from "lucide-react";
import Tooltip from "./Tooltip";
import type { MaterialLineDraft } from "../../types/materialLine";
import type { NewProductDraft, NewProductErrors } from "../../types/product";
import type { ProductGroup } from "../../types/soldProducts";
import { calculateActivityKwh } from "../../utils/calculateActivityKwh";
import { formatNumber } from "../../utils/format";
import { toNumber } from "../../utils/productDraft";

type Props = {
    draft: NewProductDraft;
    errors: NewProductErrors;
    groups: ProductGroup[];
    canSave: boolean;
    isCreated: boolean;
    isFailing: boolean;
    saveError: string | null;
    year: number;
    onChange: (changes: Partial<NewProductDraft>) => void;
    onSave: () => void;
    onCancel: () => void;
};

// An error is only shown once the field has been touched, so an untouched row is orange
// rather than red.
function fieldClassName(value: string, error: string | undefined, extra: string): string {
    let className = "form-control form-control-sm energy-field " + extra;

    if (value.trim() === "") {
        className += " energy-field-missing";
    } else if (error !== undefined) {
        className += " energy-field-error";
    }

    return className;
}

// The empty row at the top of the table, where a product is created by hand.
function NewProductRow({ draft, errors, groups, canSave, isCreated, isFailing, saveError, 
    year, onChange, onSave, onCancel }: Props) {
    //the first sale is one field at a time inside the draft
    function changeLine(changes: Partial<MaterialLineDraft>) {
        onChange({ line: { ...draft.line, ...changes } });
    }

    // The calculation is hidden until one of the two energy fields has something in it.
    // Before that there is nothing to show but question marks.
    const kwhPerYear = toNumber(draft.kwhPerYear);
    const lifetimeYears = toNumber(draft.lifetimeYears);
    const quantity = toNumber(draft.line.quantity) ?? 0;
    const activityKwh = calculateActivityKwh(quantity, kwhPerYear, lifetimeYears);
    const showCalculation = draft.kwhPerYear.trim() !== "" || draft.lifetimeYears.trim() !== "";
    const lifetimeNotNeeded = kwhPerYear === 0;

    
    // Same wording as a saved row but based on what is missing right now.
    const missingValues: string[] = [];
    if (kwhPerYear === null) {
        missingValues.push("kWh per år");
    }
    if (lifetimeYears === null && !lifetimeNotNeeded) {
        missingValues.push("livslängd");
    }
    const missingText = "Saknar " + missingValues.join(" och ") + " - räknas inte i totalen";

    //Enter saves and Esc cancels, same as when a row is edited
    function handleKeyDown(event: React.KeyboardEvent) {
        if (event.key === "Escape") {
            event.preventDefault();
            onCancel();
        }

        if (event.key === "Enter" && (event.target as HTMLElement).tagName !== "BUTTON") {
            event.preventDefault();
            if (canSave) {
                onSave();
            }
        }
    }

    return (
        <>
            <tr
                className={"energy-row energy-row-open energy-row-editing" + (isFailing ? " energy-row-failed" : "")}
                onKeyDown={handleKeyDown}>
                <td className="energy-chevron-cell">
                    <ChevronRight size={18} className="energy-chevron"/>
                </td>

                <td>
                    <div className="energy-new-fields">
                        <div>
                            <label className="energy-new-label" htmlFor="new-product-name">Produktnamn</label>
                            <input
                                id="new-product-name"
                                type="text"
                                className={fieldClassName(draft.name, errors.name, "")}
                                value={draft.name}
                                placeholder="Saknas"
                                autoFocus
                                disabled={isCreated}
                                onChange={(event) => onChange({ name: event.target.value })}/>
                        </div>

                        <div>
                            <label className="energy-new-label" htmlFor="new-product-article">Artikelnummer</label>
                            <input
                                id="new-product-article"
                                type="text"
                                className={fieldClassName(draft.articleNo, errors.articleNo, "")}
                                value={draft.articleNo}
                                placeholder="Saknas"
                                disabled={isCreated}
                                onChange={(event) => onChange({ articleNo: event.target.value })}/>

                        </div>
                        
                        {isCreated && (
                            <p className="energy-new-label">
                                Produkten är skapad. Namn och artikelnummer kan inte ändras här.
                            </p>
                        )}

                    </div>
                </td>

                <td className="energy-new-cell">
                    {/* The group is optional, so it is never marked orange. */}
                    <select
                        aria-label="Produktgrupp"
                        className="form-select form-select-sm energy-field"
                        value={draft.groupId ?? ""}
                        onChange={(event) => onChange({ groupId: event.target.value === "" ? null : event.target.value })}>
                        <option value="">Lägg till grupp</option>
                        {groups.map((group) => (
                            <option key={group.id} value={group.id}>{group.name}</option>
                        ))}
                    </select>
                </td>

                {/* The total is a sum of the sales below, so it is read-only here too.
                    The hint goes away as soon as there is a number to show. */}
                <td className="text-end energy-new-cell">
                    {draft.line.quantity.trim() === "" ? (
                        <Tooltip text="Summa av försäljningen – fylls i listan nedan">
                            <span className="d-inline-flex align-items-center gap-1 text-secondary">
                                <Info size={14}/> 0
                            </span>
                        </Tooltip>
                    ) : (
                        formatNumber(quantity)
                    )}
                </td>

                {/* Same warning a row being edited shows while the values are missing */}
                <td className="text-end fw-semibold energy-new-cell">
                    {activityKwh === null ? (
                        <Tooltip text={missingText}>
                            <TriangleAlert size={18} className="energy-warning-icon"/>
                        </Tooltip>
                    ) : activityKwh === 0 ? (
                        <span className="fw-normal text-secondary">0</span>
                    ) : (
                        formatNumber(activityKwh)
                    )}
                </td>

                <td className="text-end energy-new-cell">
                    <div className="d-inline-flex align-items-center gap-1">
                        <button
                            type="button"
                            aria-label="Avbryt"
                            className="btn btn-sm energy-edit-button"
                            onClick={onCancel}>
                            <X size={18}/>
                        </button>

                        <button
                            type="button"
                            className="btn btn-sm energy-save-button d-inline-flex align-items-center gap-1"
                            disabled={!canSave}
                            onClick={onSave}>
                            <Check size={16}/> Spara
                        </button>
                    </div>
                </td>
            </tr>

            <tr className="energy-details-row energy-details-editing" onKeyDown={handleKeyDown}>
                <td></td>
                <td colSpan={5}>
                {saveError !== null && (
                        <div className="alert alert-danger py-2" role="alert">{saveError}</div>
                    )}
                    <dl className="energy-details-grid">
                        <div>
                            <dt>kWh per år</dt>
                            <dd className="energy-details-number">
                                <div className="d-flex align-items-center gap-1">
                                    <input
                                        type="text"
                                        inputMode="decimal"
                                        aria-label="kWh per år"
                                        className={"form-control form-control-sm energy-field energy-number-field" +
                                            (errors.kwhPerYear === undefined ? "" : " energy-field-error")}
                                        value={draft.kwhPerYear}
                                        placeholder="Lägg till"
                                        onFocus={(event) => event.target.select()}
                                        onChange={(event) => onChange({ kwhPerYear: event.target.value })}/>
                                    <span className="small text-secondary">kWh</span>
                                </div>
                                {errors.kwhPerYear !== undefined && (
                                    <div className="small text-danger mt-1">{errors.kwhPerYear}</div>
                                )}
                            </dd>
                        </div>

                        <div>
                            <dt>Livslängd</dt>
                            <dd className="energy-details-number">
                                <div className="d-flex align-items-center gap-1">
                                    <input
                                        type="text"
                                        inputMode="decimal"
                                        aria-label="Livslängd"
                                        className={"form-control form-control-sm energy-field energy-number-field" +
                                            (errors.lifetimeYears === undefined ? "" : " energy-field-error")}
                                        value={draft.lifetimeYears}
                                        placeholder="Lägg till"
                                        onFocus={(event) => event.target.select()}
                                        onChange={(event) => onChange({ lifetimeYears: event.target.value })}/>
                                    <span className="small text-secondary">år</span>
                                </div>
                                {errors.lifetimeYears !== undefined && (
                                    <div className="small text-danger mt-1">{errors.lifetimeYears}</div>
                                )}
                            </dd>
                        </div>

                        <div>
                            <dt>Mätkvalitet användning</dt>
                            <dd>
                                <div className="energy-quality-switch">
                                    <button
                                        type="button"
                                        className={draft.measurementQuality === "measured"
                                            ? "energy-pill energy-pill-green" : "energy-pill energy-pill-off"}
                                        onClick={() => onChange({ measurementQuality: "measured" })}>
                                        Uppmätt
                                    </button>

                                    <button
                                        type="button"
                                        className={draft.measurementQuality === "estimated"
                                            ? "energy-pill" : "energy-pill energy-pill-off"}
                                        onClick={() => onChange({ measurementQuality: "estimated" })}>
                                        Uppskattad
                                    </button>
                                </div>
                            </dd>
                        </div>

                        <div>
                            <dt>Kommentar</dt>
                            <dd>
                                <input
                                    type="text"
                                    aria-label="Kommentar"
                                    className="form-control form-control-sm energy-field"
                                    value={draft.comment}
                                    placeholder="Valfritt"
                                    onChange={(event) => onChange({ comment: event.target.value })}/>
                            </dd>
                        </div>
                    </dl>

                    <p className="small text-secondary mt-3 mb-0">
                        kWh per år och livslängd behövs för energiberäkningen, men kan läggas till senare.
                    </p>

                    {/* The same list as for a saved product but with one unsaved line.
                        It is written out here instead of reusing SalesLines  */}
                    <div className="energy-sales">
                        <div className="energy-sales-header">
                            <PackageCheck size={16}/>
                            <h4 className="energy-sales-title">Försäljning {year}</h4>
                            <span className="small border-start ps-2">Underlag för totalt antal</span>
                        </div>

                        <table className="energy-sales-table">
                            <thead>
                                <tr>
                                    <th>Datum</th>
                                    <th className="text-end">Antal</th>
                                    <th>Datakvalitet</th>
                                    <th>Kommentar</th>
                                    <th></th>
                                </tr>
                            </thead>

                            <tbody>
                                <tr className="energy-sales-editing">
                                    <td>
                                        <input
                                            type="date"
                                            aria-label="Datum"
                                            className={"form-control form-control-sm energy-field energy-sales-date-field" +
                                                (errors.date === undefined ? "" : " energy-field-error")}
                                            value={draft.line.date}
                                            onChange={(event) => changeLine({ date: event.target.value })}/>

                                        {errors.date !== undefined && (
                                            <div className="small text-danger mt-1">{errors.date}</div>
                                        )}
                                    </td>

                                    <td className="text-end">
                                        <input
                                            type="text"
                                            inputMode="decimal"
                                            aria-label="Antal"
                                            className={fieldClassName(draft.line.quantity, errors.quantity,
                                                "energy-number-field text-end")}
                                            value={draft.line.quantity}
                                            placeholder="Saknas"
                                            onFocus={(event) => event.target.select()}
                                            onChange={(event) => changeLine({ quantity: event.target.value })}/>

                                        {draft.line.quantity.trim() !== "" && errors.quantity !== undefined && (
                                            <div className="small text-danger mt-1">{errors.quantity}</div>
                                        )}
                                    </td>

                                    <td>
                                        <select
                                            aria-label="Datakvalitet"
                                            className="form-select form-select-sm energy-field"
                                            value={draft.line.measurementQuality}
                                            onChange={(event) => changeLine({
                                                measurementQuality: event.target.value === "measured" ? "measured" : "estimated" })}>
                                            <option value="measured">Verifierad</option>
                                            <option value="estimated">Uppskattad</option>
                                        </select>
                                    </td>

                                    <td>
                                        <input
                                            type="text"
                                            aria-label="Kommentar till försäljningen"
                                            className="form-control form-control-sm energy-field"
                                            value={draft.line.comment}
                                            placeholder="Valfritt"
                                            onChange={(event) => changeLine({ comment: event.target.value })}/>
                                    </td>

                                    <td></td>
                                </tr>
                            </tbody>
                        </table>

                        <p className="small text-secondary mt-2 mb-0">
                            Försäljningen sparas tillsammans med produkten. Fler rader lägger du till när
                            produkten finns.
                        </p>
                    </div>

                    <div className="energy-calculation">
                        {showCalculation && (
                            <>
                                <Calculator size={16}/>
                                <span>{formatNumber(quantity)} st</span>
                                <span> × </span>
                                {kwhPerYear === null ? (
                                    <span className="energy-missing-text">? kWh</span>) : (
                                      <span>{formatNumber(kwhPerYear)} kWh</span>
                                    )}

                                {/* Skip lifetime when it isnt needed (0 kwh) */}
                                {!lifetimeNotNeeded && (
                                    <>
                                    <span> × </span>
                                    {lifetimeYears === null ? (
                                        <span className="energy-missing-text">? år</span>) : (
                                            <span>{formatNumber(lifetimeYears)} år</span>
                                        )}
                                    </>
                                )}

                                <span> = </span>
                                {activityKwh === null ? (
                                    <span className="energy-missing-text">Räknas inte</span>) : (
                                        <strong>{formatNumber(activityKwh)} kWh</strong>
                                )}
                            </>
                        )}

                        <span className="ms-auto small">Enter (spara) / Esc (avbryt)</span>
                    </div>
                </td>
            </tr>
        </>
    );
}

export default NewProductRow;
