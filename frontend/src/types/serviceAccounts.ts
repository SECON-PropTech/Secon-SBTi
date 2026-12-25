// One of the 26 categories that purchased services are reported in.
export type ServiceCategory = {
    id: string;
    name: string;
};

// A Visma account that counts as a purchased service, and the category it is reported in.
export type ServiceAccountMapping = {
    accountNo: string;
    serviceLabel: string | null;
    serviceCategoryId: string;
    serviceCategoryName: string;
};

// What can be changed on a mapping. The account number can't be changed.
export type ServiceAccountDraft = {
    serviceCategoryId: string;
    serviceLabel: string | null;
};

export type ServiceAccountDefaultsResult = {
    categoriesAdded: number;
    accountsAdded: number;
};

export type ServiceAccountsOutcome<T> =
    | { kind: "ok"; data: T }
    | { kind: "error"; message: string };
