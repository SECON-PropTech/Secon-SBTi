import type { ChangeEvent } from "react";
import { capitalizeFirst } from "../../utils/nameRules";

// The backend allows at most 100 characters
const MAX_LENGTH = 100;

type Props = {
    id: string;
    label: string;
    value: string;
    error: string | null;
    hint?: string;
    autoFocus?: boolean;
    disabled: boolean;
    onChange: (value: string) => void;
};

// A text field for a name. The first letter is always a capital letter.
function NameField({ id, label, value, error, hint, autoFocus = false, disabled, onChange }: Props) {
    function handleChange(event: ChangeEvent<HTMLInputElement>) {
        const input = event.target;
        const cursor = input.selectionStart;

        // Changing the text moves the cursor to the end so it is put back where the user is typing
        input.value = capitalizeFirst(input.value);
        input.setSelectionRange(cursor, cursor);

        onChange(input.value);
    }

    return (
        <div className="users-field">
            <label className="users-label" htmlFor={id}>{label}</label>

            <input
                id={id}
                type="text"
                autoComplete="off"
                className={error === null ? "form-control" : "form-control users-field-invalid"}
                aria-invalid={error !== null}
                maxLength={MAX_LENGTH}
                autoFocus={autoFocus}
                value={value}
                onChange={handleChange}
                disabled={disabled}/>

            {error !== null && <p className="users-field-error" role="alert">{error}</p>}
            {error === null && hint !== undefined && <p className="users-hint">{hint}</p>}
        </div>
    );
}

export default NameField;


