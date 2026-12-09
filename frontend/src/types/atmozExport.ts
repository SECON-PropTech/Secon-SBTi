/** One row for the Atmoz tab "3.1 Köpta varor". The fields are columns B–M in order. */
export type AtmozPurchasedGoodRow = {
    orgLevel1: string;
    orgLevel2: string | null;
    orgLevel3: string | null;
    supplier: string;
    productionRegion: string | null;
    // null when the supplier has no category allocation.
    category: string | null;
    goods: string | null;
    specification: string | null;
    activityData: number;
    unit: string;
    measuredOrEstimated: string;
    comment: string | null;
};

export type AtmozPurchasedGoodsExport = {
    year: number;
    rows: AtmozPurchasedGoodRow[];
};
