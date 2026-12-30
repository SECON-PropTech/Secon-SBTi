import { Fragment } from "react";
import { FileText, ShieldCheck } from "lucide-react";
import type { Permissions } from "../../types/role";
import { SCOPES } from "../../utils/permissions";

type Props = {
    permissions: Permissions;
};

// What a user may do as small badges under the status line. Administratör and Rapportör
// already cover every scope so they are shown alone. Everyone else gets one pill per level.
function PermissionBadges({ permissions }: Props) {
    if (permissions.isAdmin) {
        return (
            <span className="users-badge users-badge-admin" title="Full behörighet till allt i systemet">
                <ShieldCheck size={12}/>
                Administratör
            </span>
        );
    }

    if (permissions.isReporter) {
        return (
            <span className="users-badge users-badge-reporter" title="Läsa, redigera, importera och hantera tjänstekonton">
                <FileText size={12}/>
                Rapportör
            </span>
        );
    }

    const granted = SCOPES.filter((scope) => permissions.scopes[scope.code] !== "none");

    if (granted.length === 0) {
        return <span className="users-badge-empty">Inga behörigheter</span>;
    }

    return (
        <>
            {granted.map((scope) => (
                <Fragment key={scope.code}>
                    <span className="users-badge users-badge-read" title={scope.label + ": läsa"}>
                        {scope.code} Läsa
                    </span>

                    {permissions.scopes[scope.code] === "edit" && (
                        <span className="users-badge users-badge-edit" title={scope.label + ": redigera"}>
                            {scope.code} Redigera
                        </span>
                    )}
                </Fragment>
            ))}
        </>
    );
}

export default PermissionBadges;
