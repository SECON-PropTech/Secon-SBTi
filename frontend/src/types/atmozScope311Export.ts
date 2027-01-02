export type AtmozScope311Row = {
    orgLevel1: string;
    orgLevel2: string | null;
    orgLevel3: string | null;
    country: string | null;
    productType: string;
    usage: string;
    activityData: number;
    unit: string;
    measuredOrEstimated: string;
    comment: string | null;
};

export type EnergyProductRow = {
    productId: string;
    articleNo: string | null;
    name: string;
    groupId: string | null;
    groupName: string | null;
    quantity: number;
    kwhPerYear: number | null;
    lifetimeYears: number | null;
    measurementQuality: string;
    comment: string | null;
    activityKwh: number | null;
    missing: string[];
};

export type AtmozScope311ExportResponse = {
    year: number;
    rows: AtmozScope311Row[];
    incompleteProducts: EnergyProductRow[];
    totalActivityKwh: number;
};