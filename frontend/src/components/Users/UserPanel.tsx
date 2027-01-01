import { useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import { Eye, EyeOff, KeyRound, LockKeyhole, Trash2, X } from "lucide-react";
import type { User, UserDetails } from "../../types/user";
import type { Permissions } from "../../types/role";
import { samePermissions } from "../../utils/permissions";
import { useScrollLock } from "../../hooks/useScrollLock";
import Initials from "./Initials";
import PermissionFields from "./PermissionFields";

type Props = {
    user: User | null;
    users: User[];
    isMe: boolean;
    initialPermissions: Permissions;
    isWorking: boolean;
    error: string | null;
    isClosing: boolean;
    onClosed: () => void;
    onClose: () => void;
    onSave: (details: UserDetails, password: string | null, existing: 
        User | null, permissions: Permissions) => void;
    onPassword: (user: User) => void;
    onRemovePassword: (user: User) => void;
    onDelete: (user: User) => void;
};

type Errors = {
    email?: string;
};

// Only the first letter is forced. Leaving the rest alone keeps "von Neumann" and "McDonald" intact.
function capitalize(value: string): string {
    const text = value.trim();
    return text === "" ? "" : text.charAt(0).toUpperCase() + text.slice(1);
}

// Empty fields are already handled by the orange marking and the disabled button,
// so only the two things the user cannot see for themselves are checked here.
function findEmailError(email: string, others: User[]): string | null {
    const text = email.trim().toLowerCase();

    if (!text.includes("@") || !text.includes(".") || text.startsWith("@") || text.endsWith(".")) {
        return "Ogiltig e-postadress";
    }

    if (others.some((other) => other.email !== null && other.email.toLowerCase() === text)) {
        return "E-posten används redan";
    }

    return null;
}

// The panel that slides in from the right. Used for both "Ny användare" and "Ändra".
function UserPanel({ user, users, isMe, initialPermissions, isWorking, error, 
    isClosing, onClosed, onClose, onSave, onPassword, onRemovePassword, onDelete }: Props) {
    const [firstName, setFirstName] = useState(user?.firstName ?? "");
    const [lastName, setLastName] = useState(user?.lastName ?? "");
    const [email, setEmail] = useState(user?.email ?? "");
    const [password, setPassword] = useState("");
    const [showPassword, setShowPassword] = useState(false);
    const [errors, setErrors] = useState<Errors>({});
    const [permissions, setPermissions] = useState<Permissions>(initialPermissions);

    useScrollLock();

    const isNew = user === null;

    // A new user needs all three fields. An existing one needs at least one real change,
    // and a changed role counts, otherwise a pure permission change can't be saved.
    const canSave = isNew
        ? firstName.trim() !== "" && lastName.trim() !== "" && email.trim() !== ""
        : firstName !== user.firstName
            || lastName !== user.lastName
            || email !== (user.email ?? "")
            || !samePermissions(permissions, initialPermissions);

    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        if (!canSave || isWorking) {
            return;
        }

        const others = users.filter((other) => other.id !== user?.id);
        const emailError = findEmailError(email, others);

        if (emailError !== null) {
            setErrors({ email: emailError });
            return;
        }

        setErrors({});

        const details: UserDetails = {
            firstName: capitalize(firstName),
            lastName: capitalize(lastName),
            email: email.trim(),
        };

        onSave(details, password === "" ? null : password, user, permissions);

    }

    // Required and still empty: marked in the same orange as the missing values in 3.11.
    function fieldClassName(value: string): string {
        return value.trim() === "" ? "form-control users-field-missing" : "form-control";
    }

    return createPortal(
        <>
            <div
                className={isClosing ? "users-panel-backdrop users-panel-backdrop-closing" : "users-panel-backdrop"}
                onClick={onClose}/>

            {/* inert: nothing in the panel can be clicked or saved on its way out */}
            <aside
                className={isClosing ? "users-panel users-panel-closing" : "users-panel"}
                inert={isClosing}
                onAnimationEnd={(event) => {
                    if (event.animationName === "users-panel-out") {
                        onClosed();
                    }
                }}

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
                        <section className="users-section">
                            <h3 className="users-section-title">Uppgifter</h3>

                            <div className="users-field-row">
                                <div className="users-field">
                                    <label className="users-label" htmlFor="panel-first-name">Förnamn</label>
                                    <input
                                        id="panel-first-name"
                                        className={fieldClassName(firstName)}
                                        placeholder="Saknas"
                                        autoFocus
                                        value={firstName}
                                        onChange={(event) => setFirstName(event.target.value)}
                                        disabled={isWorking}/>
                                </div>

                                <div className="users-field">
                                    <label className="users-label" htmlFor="panel-last-name">Efternamn</label>
                                    <input
                                        id="panel-last-name"
                                        className={fieldClassName(lastName)}
                                        placeholder="Saknas"
                                        value={lastName}
                                        onChange={(event) => setLastName(event.target.value)}
                                        disabled={isWorking}/>
                                </div>
                            </div>

                            <div className="users-field">
                                <label className="users-label" htmlFor="panel-email">E-post</label>
                                <input
                                    id="panel-email"
                                    type="email"
                                    className={errors.email === undefined ? fieldClassName(email) : "form-control users-field-invalid"}
                                    placeholder="Saknas"
                                    value={email}
                                    onChange={(event) => { setEmail(event.target.value); setErrors({}); }}
                                    disabled={isWorking}/>

                                {errors.email !== undefined && <p className="users-field-error">{errors.email}</p>}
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
                        </section>

                        {user !== null && (
                            <section className="users-section">
                                <h3 className="users-section-title">Inloggning</h3>

                                <div className="users-login-row">
                                    <span className="users-login-label">Lösenord</span>

                                    <span className={user.isActivated ? "users-status users-status-active" : "users-status"}>
                                        <span className="users-status-dot"/>
                                        {user.isActivated ? "Satt" : "Saknas"}
                                    </span>
                                </div>

                                <div className="users-login-actions">
                                    <button
                                        type="button"
                                        className="users-primary-button users-small-button"
                                        onClick={() => onPassword(user)}
                                        disabled={isWorking}>

                                        <KeyRound size={16}/>
                                        {user.isActivated ? "Byt lösenord" : "Sätt lösenord"}
                                    </button>

                                    {user.isActivated && (
                                        <button
                                            type="button"
                                            className="users-ghost-button users-small-button"
                                            onClick={() => onRemovePassword(user)}
                                            disabled={isWorking}>

                                            <LockKeyhole size={16}/>
                                            Ta bort lösenord
                                        </button>
                                    )}
                                </div>
                            </section>
                        )}

                        <PermissionFields
                            permissions={permissions}
                            isOwnAdmin={isMe && initialPermissions.isAdmin}
                            isWorking={isWorking}
                            onChange={setPermissions}/>

                    </div>

                    {error !== null && <div className="users-panel-error">{error}</div>}

                    {user !== null && (
                        <div className="users-panel-delete">
                            {isMe ? (
                                <p className="users-hint">Du kan inte ta bort dig själv.</p>
                            ) : (
                                <button
                                    type="button"
                                    className="users-text-danger-button"
                                    onClick={() => onDelete(user)}
                                    disabled={isWorking}>

                                    <Trash2 size={16}/>
                                    Ta bort användare
                                </button>
                            )}
                        </div>
                    )}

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


