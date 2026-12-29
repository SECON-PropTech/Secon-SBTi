export type VismaServicesAccount = {
    accountNo: string;
    name: string;
    serviceCategoryName: string;
    amountSek: number;
};

export type VismaServicesUnmappedAccount = {
    accountNo: string;
    name: string;
    amountSek: number;
};

// A cost that is already registered on one of the accounts for the same time.
export type VismaServicesConflict = {
    accountNo: string;
    type: "service" | "good";
    periodFrom: string;
    periodTo: string;
    isImported: boolean;
};

export type VismaServicesImportResponse = {
    fileName: string;
    company: string | null;
    resultUnit: string | null;
    periodFrom: string;
    periodTo: string;
    isPreliminary: boolean;
    canImport: boolean;
    blockers: string[];
    warnings: string[];
    issues: { rowNumber: number; code: string }[];
    previousImport: { importedAt: string; importedBy: string } | null;
    accounts: VismaServicesAccount[];
    totalSek: number;
    unmappedAccounts: VismaServicesUnmappedAccount[];
    conflicts: VismaServicesConflict[];
    importBatchId: string | null;
};

export type VismaServicesImportOutcome =
    | { kind: "ok"; data: VismaServicesImportResponse }
    | { kind: "blocked"; data: VismaServicesImportResponse }
    | { kind: "error"; message: string };
