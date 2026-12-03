export type SupplierOption = {
    id: string;
    name: string;
};

/** Loads suppliers from the existing allocation API. */
export async function getSuppliers(
    signal: AbortSignal
): Promise<SupplierOption[]> {
    const response = await fetch("/api/supplier-category-allocations/suppliers", {
        credentials: "include",
        signal,
    });

    if (response.status === 401) {
        throw new Error("Logga in för att hämta leverantörer.");
    }

    if (response.status === 403) {
        throw new Error("Du saknar behörighet att hämta leverantörer.");
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta leverantörer.");
    }

    return response.json();
}


export type SupplierAllocation = {
    purchaseCategoryId: string;
    name: string;
    share: number;
};

/** Loads the category allocation for one supplier. */
export async function getSupplierAllocation(
    supplierId: string,
    signal: AbortSignal
): Promise<SupplierAllocation[]> {
    const response = await fetch(
        `/api/supplier-category-allocations/${encodeURIComponent(supplierId)}`,
        { credentials: "include", signal }
    );

    if (response.status === 401) {
        throw new Error("Logga in för att se kategorifördelningen.");
    }

    if (response.status === 403) {
        throw new Error("Du saknar behörighet att se kategorifördelningen.");
    }

    if (response.status === 404) {
        throw new Error("Leverantören finns inte längre.");
    }

    if (!response.ok) {
        throw new Error("Kunde inte hämta kategorifördelningen.");
    }

    return response.json();
}

export async function getPurchaseCategories(signal: AbortSignal): Promise<SupplierOption[]> {
    const response = await fetch("/api/supplier-category-allocations/categories", {
        credentials: "include",
        signal,
    });

    if (!response.ok) throw new Error("Kunde inte hämta inköpskategorier.");
    return response.json();
}

/** Replaces the allocation for this supplier. */
export async function saveSupplierAllocation(
    supplierId: string,
    allocations: Pick<SupplierAllocation, "purchaseCategoryId" | "share">[]
): Promise<SupplierAllocation[]> {
    const response = await fetch(
        `/api/supplier-category-allocations/${encodeURIComponent(supplierId)}`,
        {
            method: "PUT",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ allocations }),
        }
    );

    if (response.status === 401) throw new Error("Logga in för att spara fördelningen.");
    if (response.status === 403) throw new Error("Du saknar behörighet att ändra fördelningen.");
    if (!response.ok) {
        const problem: { errors?: Record<string, string[]>; message?: string } =
            await response.json().catch(() => ({}));
        const messages = Object.values(problem.errors ?? {}).flat();
        throw new Error(messages.join(" ") || problem.message || "Kunde inte spara fördelningen.");
    }

    return response.json();
}
