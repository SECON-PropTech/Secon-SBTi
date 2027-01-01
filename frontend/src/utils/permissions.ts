import type { Permissions, Role, RoleRequest, ScopeCode, ScopeLevel } from "../types/role";

// Everything is matched on the role name, that is what the backend keeps unique

export const ADMIN_ROLE = "Administratör";
export const REPORTER_ROLE = "Rapportör";

export const SCOPES: { code: ScopeCode; label: string }[] = [
    { code: "1 & 2", label: "Förbränning och elanvändning" },
    { code: "3.1", label: "Köpta varor och tjänster" },
    { code: "3.11", label: "Användning av sålda produkter" },
    { code: "3.12", label: "Slutbehandling av sålda produkter" },
];

const READ_ROLE: Record<ScopeCode, string> = {
    "1 & 2": "Läsa 1 & 2",
    "3.1": "Läsa 3.1",
    "3.11": "Läsa 3.11",
    "3.12": "Läsa 3.12",
};

const EDIT_ROLE: Record<ScopeCode, string> = {
    "1 & 2": "Redigera 1 & 2",
    "3.1": "Redigera 3.1",
    "3.11": "Redigera 3.11",
    "3.12": "Redigera 3.12",
};

// Only used when a role is missing and has to be created. A role that already exists
// is used exactly as it is, whatever permissions someone gave it.
export const ROLE_DEFINITIONS: RoleRequest[] = [
    {
        name: ADMIN_ROLE,
        description: "Full behörighet till allt i systemet.",
        permissions: [
            "ImportVismaGoods", "ImportVismaServices", "ImportMobigo", "ManageRoles", "ManageUsers",
            "ReadPurchasedGoodsAndServices", "WritePurchasedGoodsAndServices", "ReadSoldProductUsage", "WriteSoldProductUsage",
            "ManageProductGroups", "ReadSoldProductEndOfLife", "WriteSoldProductEndOfLife",
            "ViewImports", "ManageImports", "ManageServiceAccounts", "ReadVehicles", "WriteVehicles",
        ],
    },
    {
        name: REPORTER_ROLE,
        description: "Läsa, redigera, importera och hantera tjänstekonton.",
        permissions: [
            "ImportVismaGoods", "ImportVismaServices", "ImportMobigo", "ViewImports", "ManageImports", "ManageServiceAccounts",
            "ReadPurchasedGoodsAndServices", "WritePurchasedGoodsAndServices", "ReadSoldProductUsage", "WriteSoldProductUsage", "ReadSoldProductEndOfLife", "WriteSoldProductEndOfLife",
            "ReadVehicles", "WriteVehicles",
        ],

    },
    { name: READ_ROLE["1 & 2"], description: "Läsa fordon och drivmedel.", permissions: ["ReadVehicles"] },
    { name: EDIT_ROLE["1 & 2"], description: "Redigera fordon och drivmedel.", permissions: ["ReadVehicles", "WriteVehicles"] },
    { name: READ_ROLE["3.1"], description: "Läsa köpta varor och tjänster.", permissions: ["ReadPurchasedGoodsAndServices"] },
    { name: EDIT_ROLE["3.1"], description: "Redigera köpta varor och tjänster.", permissions: ["ReadPurchasedGoodsAndServices", "WritePurchasedGoodsAndServices"] },
    { name: READ_ROLE["3.11"], description: "Läsa användning av sålda produkter.", permissions: ["ReadSoldProductUsage"] },
    { name: EDIT_ROLE["3.11"], description: "Redigera användning av sålda produkter.", permissions: ["ReadSoldProductUsage", "WriteSoldProductUsage"] },
    { name: READ_ROLE["3.12"], description: "Läsa slutbehandling av sålda produkter.", permissions: ["ReadSoldProductEndOfLife"] },
    { name: EDIT_ROLE["3.12"], description: "Redigera slutbehandling av sålda produkter.", permissions: ["ReadSoldProductEndOfLife", "WriteSoldProductEndOfLife"] },
];

export function definitionFor(name: string): RoleRequest | undefined {
    return ROLE_DEFINITIONS.find((definition) => definition.name === name);
}

export function emptyPermissions(): Permissions {
    return {
        isAdmin: false,
        isReporter: false,
        scopes: { "1 & 2": "none", "3.1": "none", "3.11": "none", "3.12": "none" },
    };
}

// Reads the checkboxes back out of the roles a user actually has. Roles that aren't
// one of the ten are ignored, so an old hand-made role shows as nothing ticked.
export function permissionsFromRoles(roleIds: string[], roles: Role[]): Permissions {
    const names = new Set(roles.filter((role) => roleIds.includes(role.id)).map((role) => role.name));
    const permissions = emptyPermissions();

    permissions.isAdmin = names.has(ADMIN_ROLE);
    permissions.isReporter = names.has(REPORTER_ROLE);

    for (const scope of SCOPES) {
        if (names.has(EDIT_ROLE[scope.code])) {
            permissions.scopes[scope.code] = "edit";
        } else if (names.has(READ_ROLE[scope.code])) {
            permissions.scopes[scope.code] = "read";
        }
    }

    return permissions;
}

// What the grid shows. Administrators and reporters cover every scope
export function scopeLevel(permissions: Permissions, code: ScopeCode): ScopeLevel {
    if (permissions.isAdmin || permissions.isReporter) {
        return "edit";
    }

    return permissions.scopes[code];
}

// Ticking Redigera also grants Läsa; unticking it leaves Läsa ticked.
export function setScopeEdit(permissions: Permissions, code: ScopeCode, on: boolean): Permissions {
    return { ...permissions, scopes: { ...permissions.scopes, [code]: on ? "edit" : "read" } };
}

// Läsa is locked while Redigera is ticked.
export function setScopeRead(permissions: Permissions, code: ScopeCode, on: boolean): Permissions {
    if (permissions.scopes[code] === "edit") {
        return permissions;
    }

    return { ...permissions, scopes: { ...permissions.scopes, [code]: on ? "read" : "none" } };
}

// The roles to save. Administratör and Rapportör already cover every scope,
// so they are sent on their own.
export function roleNamesFor(permissions: Permissions): string[] {
    if (permissions.isAdmin) {
        return [ADMIN_ROLE];
    }

    if (permissions.isReporter) {
        return [REPORTER_ROLE];
    }

    const names: string[] = [];


    // Redigera includes the read permission so each scope gives at most one role
    for (const scope of SCOPES) {
        const level = permissions.scopes[scope.code];

        if (level === "edit") {
            names.push(EDIT_ROLE[scope.code]);
        } else if (level === "read") {
            names.push(READ_ROLE[scope.code]);
        }
    }

    return names;
}

export function samePermissions(a: Permissions, b: Permissions): boolean {
    return a.isAdmin === b.isAdmin
        && a.isReporter === b.isReporter
        && SCOPES.every((scope) => a.scopes[scope.code] === b.scopes[scope.code]);
}
