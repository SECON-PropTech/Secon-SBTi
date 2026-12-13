export type AtmozScope312Row = {
    orgLevel1: string;
    orgLevel2: string | null;
    orgLevel3: string | null;
    country: string | null;
    productType: string;
    wasteType: string;
    wasteTreatment: string;
    weightKg: number;
    measuredOrEstimated: string;
    comment: string | null;
};

export type AtmozScope312ExportResponse = {
    year: number;
    rows: AtmozScope312Row[];
    productsWithoutMaterials: string[];
    totalWeightKg: number;
};