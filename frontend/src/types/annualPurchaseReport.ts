export type AnnualPurchaseTotal = {
    unit: string;
    value: number;
    count: number;
};

export type AnnualPurchaseReport = {
    year: number;
    periodFrom: string;
    periodTo: string;
    goods: AnnualPurchaseTotal[];
    services: AnnualPurchaseTotal;
};
