// Roles and permissions as returned by RolesController API

// The names of the permission enum in the backend
export type Permission =
| "ImportVismaGoods"
| "ImportVismaServices"
| "ImportMobigo"
| "ManageRoles"
| "ManageUsers"
| "ReadPurchasedGoodsAndServices"
| "WritePurchasedGoodsAndServices"
| "ReadSoldProductUsage"
| "WriteSoldProductUsage"
| "ManageProductGroups"
| "ReadSoldProductEndOfLife"
| "WriteSoldProductEndOfLife"
| "ViewImports"
| "ManageImports"
| "ManageServiceAccounts"
| "ManageMaterials"
| "ReadVehicles"
| "WriteVehicles";

export type Role = {
    id: string;
    name: string;
    description: string | null;
    permissions: Permission[];
    userCount: number;
};

export type RoleRequest = {
    name: string;
    description: string;
    permissions: Permission[];
};

export type ScopeCode = "1 & 2" | "3.1" | "3.11" | "3.12";

export type ScopeLevel = "none" | "read" | "edit";

//One level per scope instead of two booleans, so edit without read cant be stored.
export type Permissions = {
    isAdmin: boolean;
    isReporter: boolean;
    scopes: Record<ScopeCode, ScopeLevel>;
};

export type RolesOutcome =
    | { kind: "ok"; data: Role[] }
    | { kind: "error"; message: string };

    export type RoleCreateOutcome =
    | { kind: "ok"; role: Role }
    | { kind: "error"; message: string };

export type RoleActionOutcome =
    | { kind: "ok" }
    | { kind: "error"; message: string };