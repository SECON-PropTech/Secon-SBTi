import type { PageId } from "../types/navigation";

// The address of every page.
export const paths: Record<PageId, string> = {
    "imports": "/home",
    "visma-goods": "/imports/visma-goods",
    "visma-services": "/imports/visma-services",
    "mobigo": "/imports/mobigo",
    "history": "/imports/history",
    "scope-3.1": "/scope-3-1",
    "scope-3.11": "/scope-3-11",
    "scope-3.12": "/scope-3-12",
    "exports": "/exports",
    "atmoz-export": "/exports/scope-3-1",
    "atmoz-scope312-export": "/exports/scope-3-12",
    "users": "/users",
    "product-groups": "/products-and-materials",
    "materials": "/products-and-materials/materials",
    "service-accounts": "/service-accounts",
    "vehicles": "/vehicles",
};

