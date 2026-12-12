import { useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import { Eye, EyeOff, X } from "lucide-react";

import type { User, UserDetails } from "../../types/user";
import Initials from "./Initials";

type Props = {
    // null means a new user is being created.
    user: User | null;
    isWorking: boolean;
    onClose: () => void;
    onSave: (details: UserDetails, password: string | null, existing: User | null) => void;
};

// Only the first letter is forced. Leaving the rest alone keeps "von Neumann" and "McDonald" intact.
function capitalize(value: string): string {
    const text = value.trim();
    return text === "" ? "" : text.charAt(0).toUpperCase() + text.slice(1);
}

// The panel that slides in from the right. Used for both new users and edits
function UserPanel({ user, isWorking, onClose, onSave }: Props) {
    const [firstName, setFirstName] = useState(user?.firstName ?? "");
    const [lastName, setLastName] = useState(user?.lastName ?? "");
    const [email, setEmail] = useState(user?.email ?? "");
    const [password, setPassword] = useState("");
    const [showPassword, setShowPassword] = useState(false);

    const isNew = user === null;

    // A new user needs all three fields, an existing one needs at least one real change
    const canSave = isNew
        ? firstName.trim() !== "" && lastName.trim() !== "" && email.trim() !== ""
        : firstName !== user.firstName || lastName !== user.lastName || email !== (user.email ?? "");

    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!canSave || isWorking) {
            return;
        }

        const details: UserDetails = {
            firstName: capitalize(firstName),
            lastName: capitalize(lastName),
            email: email.trim(),
        };

        onSave(details, password === "" ? null : password, user);
    }

    return createPortal(
        <>
            <div className="users-panel-backdrop" onClick={onClose}/>

            <aside
                className="users-panel"
                role="dialog"
                aria-modal="true"
                aria-label={isNew ? "Ny användare" : "Ändra användare"}>

                <form className="users-panel-form" onSubmit={handleSubmit} noValidate>
                    <div className="users-panel-header">
                        <h2 className="users-panel-title">{isNew ? "Ny användare" : "Ändra användare"}</h2>

                        <button type="button" className="users-icon-button" aria-label="Stäng" onClick={onClose}>
                            <X size={18}/>
                        </button>
                    </div>

                    {user !== null && (
                        <div className="users-panel-summary">
                            <Initials firstName={user.firstName} lastName={user.lastName}/>

                            <div className="users-panel-summary-text">
                                <p className="users-card-fullname">{user.firstName} {user.lastName}</p>
                                <p className="users-card-email">{user.email ?? "Ingen e-post"}</p>
                            </div>
                        </div>
                    )}

                    <div className="users-panel-body">
                        <div className="users-field-row">
                            <div className="users-field">
                                <label className="users-label" htmlFor="panel-first-name">Förnamn</label>
                                <input
                                    id="panel-first-name"
                                    className="form-control"
                                    autoFocus
                                    value={firstName}
                                    onChange={(event) => setFirstName(event.target.value)}
                                    disabled={isWorking}
                                    required/>
                            </div>

                            <div className="users-field">
                                <label className="users-label" htmlFor="panel-last-name">Efternamn</label>
                                <input
                                    id="panel-last-name"
                                    className="form-control"
                                    value={lastName}
                                    onChange={(event) => setLastName(event.target.value)}
                                    disabled={isWorking}
                                    required/>
                            </div>
                        </div>

                        <div className="users-field">
                            <label className="users-label" htmlFor="panel-email">E-post</label>
                            <input
                                id="panel-email"
                                type="email"
                                className="form-control"
                                value={email}
                                onChange={(event) => setEmail(event.target.value)}
                                disabled={isWorking}
                                required/>
                        </div>

                        {/* The password can only be set when the user is created. After that it is its own dialog */}
                        {isNew && (
                            <div className="users-field">
                                <label className="users-label" htmlFor="panel-password">Lösenord (valfritt)</label>

                                <div className="users-password-wrapper">
                                    <input
                                        id="panel-password"
                                        type={showPassword ? "text" : "password"}
                                        autoComplete="new-password"
                                        className="form-control"
                                        value={password}
                                        onChange={(event) => setPassword(event.target.value)}
                                        disabled={isWorking}/>

                                    <button
                                        type="button"
                                        className="users-password-toggle"
                                        aria-label={showPassword ? "Dölj lösenord" : "Visa lösenord"}
                                        onClick={() => setShowPassword(!showPassword)}>
                                        {showPassword ? <EyeOff size={16} /> : <Eye size={16}/>}
                                    </button>
                                </div>

                                <p className="users-hint">
                                   Lämnas fältet tomt kan användaren inte logga in förrän ett lösenord har angetts.
                                </p>
                            </div>
                        )}
                    </div>

                    <div className="users-panel-footer">
                        <button type="button" className="users-ghost-button" onClick={onClose} disabled={isWorking}>
                            Avbryt
                        </button>

                        <button type="submit" className="users-primary-button" disabled={!canSave || isWorking}>
                            {isWorking ? "Sparar .." : isNew ? "Skapa användare" : "Spara"}
                        </button>
                    </div>
                </form>
            </aside>
        </>,
        document.body
    );
}

export default UserPanel;
