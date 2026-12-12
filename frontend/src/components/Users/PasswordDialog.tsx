import { useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import { Check, Eye, EyeOff } from "lucide-react";
import type { User } from "../../types/user";

// The backend requires 8-100 characters (SetPasswordRequest in UserDtos.cs)
const MIN_PASSWORD = 8;

type Props = {
    user: User;
    isWorking: boolean;
    onClose: () => void;
    onSave: (user: User, password: string) => void;
};

// Sets or changes the password for one user.
function PasswordDialog({ user, isWorking, onClose, onSave }: Props) {
    const [password, setPassword] = useState("");
    const [repeat, setRepeat] = useState("");
    const [showPassword, setShowPassword] = useState(false);

    const isLongEnough = password.length >= MIN_PASSWORD;
    const doesMatch = password !== "" && password === repeat;

    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!isLongEnough || !doesMatch || isWorking) {
            return;
        }

        onSave(user, password);
    }

    return createPortal(
        <div className="users-dialog-backdrop" onClick={onClose}>
            <div
                className="users-dialog"
                role="dialog"
                aria-modal="true"
                onClick={(event) => event.stopPropagation()}>

                <form onSubmit={handleSubmit} noValidate>
                    <h2 className="users-dialog-title">
                        {user.isActivated ? "Byt lösenord" : "Sätt lösenord"}
                    </h2>

                    <p className="users-dialog-body">För {user.firstName} {user.lastName}</p>

                    <div className="users-field">
                        <label className="users-label" htmlFor="new-password">Nytt lösenord</label>

                        <div className="users-password-wrapper">
                            <input
                                id="new-password"
                                type={showPassword ? "text" : "password"}
                                autoComplete="new-password"
                                className="form-control"
                                autoFocus
                                value={password}
                                onChange={(event) => setPassword(event.target.value)}
                                disabled={isWorking}/>

                            <button
                                type="button"
                                className="users-password-toggle"
                                aria-label={showPassword ? "Dölj lösenorden" : "Visa lösenord"}
                                onClick={() => setShowPassword(!showPassword)}>

                                {showPassword ? <EyeOff size={16} /> : <Eye size={16} />}
                            </button>
                        </div>
                    </div>

                    <div className="users-field">
                        <label className="users-label" htmlFor="repeat-password">Upprepa lösenord</label>
                        <input
                            id="repeat-password"
                            type={showPassword ? "text" : "password"}
                            autoComplete="new-password"
                            className="form-control"
                            value={repeat}
                            onChange={(event) => setRepeat(event.target.value)}
                            disabled={isWorking}/>

                    </div>

                    <ul className="users-requirements">
                        <li className={isLongEnough ? "users-requirement users-requirement-met" : "users-requirement"}>
                            <Check size={14}/>
                            Minst {MIN_PASSWORD} tecken
                        </li>

                        <li className={doesMatch ? "users-requirement users-requirement-met" : "users-requirement"}>
                            <Check size={14}/>
                            Lösenorden matchar
                        </li>
                    </ul>

                    <div className="users-dialog-actions">
                        <button type="button" className="users-ghost-button" onClick={onClose} disabled={isWorking}>
                            Avbryt
                        </button>

                        <button
                            type="submit"
                            className="users-primary-button"
                            disabled={!isLongEnough || !doesMatch || isWorking}>

                            Spara lösenord
                        </button>
                    </div>
                </form>
            </div>
        </div>,
        document.body
    );
}

export default PasswordDialog;
