export type VismaGoodsRowsSummary = {
    count: number;
    netSek: number;
};

export type VismaGoodsRow = {
    rowNumber: number;
    account: string;
    voucher: string;
    date: string;
    text: string;
    netSek: number;
};

export type VismaGoodsImportResponse = {
    fileName: string;
    company: string | null;
    periodFrom: string | null;
    periodTo: string | null;
    isPreliminary: boolean;
    accounts: { number: string; name: string }[];
    canImport: boolean;
    blockers: string[];
    warnings: string[];
    issues: { rowNumber: number; code: string }[];
    previousImport: { importedAt: string; importedBy: string } | null;
    toImport: VismaGoodsRowsSummary;
    alreadyImported: VismaGoodsRowsSummary;
    withoutSupplier: VismaGoodsRowsSummary;
    accountsWithServices: string[];
    newSuppliers: string[];
    rowsWithoutSupplier: VismaGoodsRow[];
    importBatchId: string | null;
};

export type VismaGoodsImportOutcome =
    | { kind: "ok"; data: VismaGoodsImportResponse }
    | { kind: "blocked"; data: VismaGoodsImportResponse }
    | { kind: "error"; message: string };
