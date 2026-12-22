import { Fragment } from "react";
import type { Permissions } from "../../types/role";
import { SCOPES, scopeLevel, setScopeEdit, setScopeRead } from "../../utils/permissions";

type Props = {
    permissions: Permissions;
    isOwnAdmin: boolean;
    isWorking: boolean;
    onChange: (permissions: Permissions) => void;
};

// The Roller section of the panel. Administratör and Rapportör both cover every scope
//either one greys out the grid and shows all scope-related boxes ticked
function PermissionFields({ permissions, isOwnAdmin, isWorking, onChange }: Props) {
    const isLocked = permissions.isAdmin || permissions.isReporter;

    return (
        <section className="users-section">
            <h3 className="users-section-title">Roller</h3>

            <div className="users-role-row">
                <input
                    id="panel-admin"
                    type="checkbox"
                    className="users-checkbox"
                    checked={permissions.isAdmin}
                    disabled={isWorking || isOwnAdmin}
                    onChange={(event) => onChange({ ...permissions, isAdmin: event.target.checked })}/>

                <div>
                    <label className="users-role-label" htmlFor="panel-admin">Administratör</label>
                    <p className="users-hint">Full behörighet till allt i systemet.</p>

                    {/* Without this you could take away your own rights and not get back in */}
                    {isOwnAdmin && <p className="users-hint">Du kan inte ta bort din egen administratörsroll.</p>}
                </div>
            </div>

            <div className="users-role-row">
                <input
                    id="panel-reporter"
                    type="checkbox"
                    className="users-checkbox"
                    checked={permissions.isAdmin || permissions.isReporter}
                    disabled={isWorking || permissions.isAdmin}
                    onChange={(event) => onChange({ ...permissions, isReporter: event.target.checked })}/>

                <div>
                    <label className="users-role-label" htmlFor="panel-reporter">Rapportör</label>
                    <p className="users-hint">Läsa, redigera, importera och hantera tjänstekonton.</p>
                </div>
            </div>

            <div className={isLocked ? "users-scope-block users-scope-block-locked" : "users-scope-block"}>
                <h4 className="users-section-title">Behörighet</h4>

                <div className="users-scope-grid" role="group" aria-label="Behörighet per scope">
                    <span className="users-scope-heading">Scope</span>
                    <span className="users-scope-heading users-scope-heading-center">Läsa</span>
                    <span className="users-scope-heading users-scope-heading-center">Redigera</span>

                    {SCOPES.map((scope) => {
                        const level = scopeLevel(permissions, scope.code);

                        return (
                            <Fragment key={scope.code}>
                                <span className="users-scope-name">
                                    <span className="users-scope-pill">{scope.code}</span>
                                    {scope.label}
                                </span>

                                <span className="users-scope-cell">
                                    <input
                                        type="checkbox"
                                        className="users-checkbox"
                                        aria-label={"Läsa " + scope.code}
                                        checked={level !== "none"}
                                        disabled={isWorking || isLocked || level === "edit"}
                                        onChange={(event) => onChange(setScopeRead(permissions, scope.code, event.target.checked))}/>
                                </span>

                                <span className="users-scope-cell">
                                    <input
                                        type="checkbox"
                                        className="users-checkbox"
                                        aria-label={"Redigera " + scope.code}
                                        checked={level === "edit"}
                                        disabled={isWorking || isLocked}
                                        onChange={(event) => onChange(setScopeEdit(permissions, scope.code, event.target.checked))}/>
                                </span>
                            </Fragment>
                        );
                    })}
                </div>
            </div>
        </section>
    );
}

export default PermissionFields;
